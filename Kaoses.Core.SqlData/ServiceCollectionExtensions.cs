using Kaoses.Core.SqlData.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

namespace Kaoses.Core.SqlData
{
    /// <summary>
    /// DI registration helpers for Kaoses.Core.SqlData.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds SQLite core services to the service collection.
        /// </summary>
        public static IServiceCollection AddSqliteCore(this IServiceCollection services, string connectionString)
        {
            // Register a singleton factory and the service which uses it.
            services.AddSingleton<ISqliteConnectionFactory>(sp => new SqliteConnectionFactory(connectionString));
            services.AddSingleton<ISqliteService>(sp => new SqliteService(sp.GetRequiredService<ISqliteConnectionFactory>()));

            // Migration runner - consumers should register concrete IMigration implementations.
            services.AddSingleton<Interfaces.IMigrationService, Migrations.MigrationService>();

            // Register example migration so consumers have a starting point. Consumers can add their own migrations.
            services.AddSingleton<Interfaces.IMigration, Migrations.InitialCreateMigration>();

            // Register a default migration locker and run migrations automatically at startup.
            services.AddSingleton<Interfaces.IMigrationLocker, Migrations.SqliteMigrationLocker>();
            services.AddHostedService<Migrations.MigrationHostedService>();

            // Register any IMigration implementations found in the calling AppDomain by default.
            RegisterMigrationsFromAssemblies(services, Array.Empty<Assembly>());

            return services;
        }

        /// <summary>
        /// Adds SQLite core services to the service collection using configuration.
        /// The method attempts to read a connection string via configuration.GetConnectionString(key) and falls back to configuration[key].
        /// </summary>
        public static IServiceCollection AddSqliteCore(this IServiceCollection services, IConfiguration configuration, string key)
        {
            var connectionString = configuration.GetConnectionString(key) ?? configuration[key];
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException($"Connection string '{key}' not found in configuration.", nameof(key));
            }

            return services.AddSqliteCore(connectionString);
        }

        /// <summary>
        /// Adds SQLite core services and scans the provided assemblies for <see cref="IMigration"/> implementations.
        /// If no assemblies are provided, the current AppDomain assemblies are scanned.
        /// </summary>
        public static IServiceCollection AddSqliteCore(this IServiceCollection services, string connectionString, params Assembly[] migrationsAssemblies)
        {
            services.AddSqliteCore(connectionString);
            RegisterMigrationsFromAssemblies(services, migrationsAssemblies ?? Array.Empty<Assembly>());
            return services;
        }

        /// <summary>
        /// Adds SQLite core services using configuration and scans the provided assemblies for migrations.
        /// </summary>
        public static IServiceCollection AddSqliteCore(this IServiceCollection services, IConfiguration configuration, string key, params Assembly[] migrationsAssemblies)
        {
            var connectionString = configuration.GetConnectionString(key) ?? configuration[key];
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException($"Connection string '{key}' not found in configuration.", nameof(key));
            }

            services.AddSqliteCore(connectionString);
            RegisterMigrationsFromAssemblies(services, migrationsAssemblies ?? Array.Empty<Assembly>());
            return services;
        }

        private static void RegisterMigrationsFromAssemblies(IServiceCollection services, Assembly[] assemblies)
        {
            var toScan = (assemblies == null || assemblies.Length == 0)
                ? AppDomain.CurrentDomain.GetAssemblies()
                : assemblies;

            var types = toScan
                .Where(a => !a.IsDynamic)
                .SelectMany(a => GetLoadableTypes(a))
                .Where(t => typeof(Interfaces.IMigration).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract)
                .ToList();

            foreach (var t in types)
            {
                services.AddSingleton(typeof(Interfaces.IMigration), t);
            }
        }

        // Safely get types from an assembly without throwing for reflection-only or dynamic assemblies.
        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null)!;
            }
            catch
            {
                return Array.Empty<Type>();
            }
        }
    }
}
