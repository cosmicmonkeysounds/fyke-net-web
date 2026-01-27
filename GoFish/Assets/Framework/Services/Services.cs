using System;
using System.Collections.Generic;
using UnityEngine;

namespace Framework.Services
{
    
    /// <summary>
    /// Service locator pattern for global services.
    /// Services register themselves on Awake, components get them when needed.
    /// </summary>
    public static class Services
    {
        private static readonly Dictionary<Type, object> _services = new();

        public static bool Register<T>(T service) where T : IService
        {
            var type = service.GetType();
        
            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"Service {type.Name} already registered. Overwriting.");
            }
        
            _services[type] = service;
            Debug.Log($"✓ Service registered: {type.Name}");
            return true;
        }

        public static T Get<T>() where T : class
        {
            var type = typeof(T);
        
            if (_services.TryGetValue(type, out var service))
            {
                return service as T;
            }
        
            Debug.LogError($"Service {type.Name} not found! Did you forget to register it?");
            return null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            var type = typeof(T);
        
            if (_services.TryGetValue(type, out var obj))
            {
                service = obj as T;
                return service != null;
            }
        
            service = null;
            return false;
        }

        public static bool Unregister<T>(T service) where T : IService
        {
            var type = service.GetType();
        
            if (_services.Remove(type))
            {
                Debug.Log($"✗ Service unregistered: {type.Name}");
                return true;
            }

            return false;
        }

        public static void Clear()
        {
            _services.Clear();
            Debug.Log("All services cleared");
        }
    }
}