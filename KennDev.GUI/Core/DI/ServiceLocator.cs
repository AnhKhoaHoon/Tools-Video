using System;
using System.Collections.Concurrent;

namespace KennDev.VideoTools.Core.DI
{
    /// <summary>
    /// Lightweight Service Locator / DI Container
    /// Design Pattern: Service Locator + Factory Pattern
    /// SOLID: Dependency Inversion - Các class register interface, resolve implementation
    /// 
    /// Note: Trong production, nên dùng Microsoft.Extensions.DependencyInjection
    /// Đây là lightweight version để demo pattern
    /// </summary>
    public class ServiceLocator
    {
        private static readonly Lazy<ServiceLocator> _instance = new(() => new ServiceLocator());
        public static ServiceLocator Current => _instance.Value;

        private readonly ConcurrentDictionary<Type, Func<object>> _factories = new();
        private readonly ConcurrentDictionary<Type, object> _singletons = new();
        private readonly object _lock = new();

        private ServiceLocator() { }

        #region Registration

        /// <summary>
        /// Register transient service (new instance mỗi lần resolve)
        /// </summary>
        public void Register<TInterface, TImplementation>() where TImplementation : TInterface, new()
        {
            _factories[typeof(TInterface)] = () => new TImplementation();
        }

        /// <summary>
        /// Register với factory function
        /// </summary>
        public void Register<TInterface>(Func<TInterface> factory) where TInterface : class
        {
            _factories[typeof(TInterface)] = () => factory()!;
        }

        /// <summary>
        /// Register singleton (1 instance duy nhất)
        /// </summary>
        public void RegisterSingleton<TInterface, TImplementation>() 
            where TInterface : class 
            where TImplementation : class, TInterface, new()
        {
            RegisterSingleton<TInterface>(new TImplementation());
        }

        /// <summary>
        /// Register existing instance as singleton
        /// </summary>
        public void RegisterSingleton<TInterface>(TInterface instance) where TInterface : class
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            _singletons[typeof(TInterface)] = instance;
        }

        /// <summary>
        /// Register lazy singleton (chỉ khởi tạo khi resolve lần đầu)
        /// </summary>
        public void RegisterLazySingleton<TInterface>(Func<TInterface> factory) where TInterface : class
        {
            _factories[typeof(TInterface)] = () =>
            {
                lock (_lock)
                {
                    var type = typeof(TInterface);
                    if (!_singletons.TryGetValue(type, out var instance))
                    {
                        instance = factory()!;
                        _singletons[type] = instance;
                    }
                    return instance;
                }
            };
        }

        #endregion

        #region Resolution

        /// <summary>
        /// Resolve service by interface
        /// </summary>
        public TInterface Resolve<TInterface>() where TInterface : class
        {
            var type = typeof(TInterface);

            // Check singleton first
            if (_singletons.TryGetValue(type, out var singleton))
            {
                return (TInterface)singleton;
            }

            // Then try factory
            if (_factories.TryGetValue(type, out var factory))
            {
                return (TInterface)factory();
            }

            throw new InvalidOperationException($"Service {type.Name} is not registered.");
        }

        /// <summary>
        /// Try resolve - không throw exception nếu không tìm thấy
        /// </summary>
        public TInterface? TryResolve<TInterface>() where TInterface : class
        {
            try
            {
                return Resolve<TInterface>();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Check if service is registered
        /// </summary>
        public bool IsRegistered<TInterface>()
        {
            var type = typeof(TInterface);
            return _singletons.ContainsKey(type) || _factories.ContainsKey(type);
        }

        #endregion

        #region Cleanup

        /// <summary>
        /// Unregister service
        /// </summary>
        public void Unregister<TInterface>()
        {
            var type = typeof(TInterface);
            _singletons.TryRemove(type, out _);
            _factories.TryRemove(type, out _);
        }

        /// <summary>
        /// Clear all registrations
        /// </summary>
        public void Clear()
        {
            _singletons.Clear();
            _factories.Clear();
        }

        #endregion
    }
}
