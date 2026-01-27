using System;
using UnityEngine;

namespace Framework.Data
{
    /// <summary>
    /// Generic base class for ScriptableObjects that hold a reference to a runtime instance.
    /// Provides a decoupled way to reference and interact with objects throughout the project.
    /// </summary>
    /// <typeparam name="T">The interface or class type this data asset references.</typeparam>
    public abstract class DataAsset<T> : ScriptableObject, IDataAsset where T : class
    {
        /// <summary>
        /// The registered instance.
        /// </summary>
        public T Instance { get; protected set; }

        #region IDataAsset Implementation

        object IDataAsset.Instance => Instance;

        Type IDataAsset.InstanceType => Instance?.GetType();

        bool IDataAsset.Register(object instance)
        {
            if (instance is T typed)
            {
                return Register(typed);
            }

            Debug.LogWarning($"[{GetType().Name}] Cannot register instance of type {instance?.GetType().Name ?? "null"} - expected {typeof(T).Name}");
            return false;
        }

        #endregion

        /// <summary>
        /// Registers an instance with this data asset.
        /// </summary>
        public virtual bool Register(T instance)
        {
            if (Instance != null)
            {
                Debug.LogWarning($"[{GetType().Name}] Instance already registered on {name}");
                return false;
            }

            if (instance == null)
            {
                Debug.LogWarning($"[{GetType().Name}] Cannot register null instance");
                return false;
            }

            Debug.Log($"[{GetType().Name}] Registering {name} on {instance.GetType().Name}");
            Instance = instance;
            OnRegistered(instance);
            return true;
        }

        /// <summary>
        /// Unregisters the current instance.
        /// </summary>
        public virtual bool Unregister()
        {
            if (Instance == null)
            {
                Debug.LogWarning($"[{GetType().Name}] No instance registered on {name}");
                return false;
            }

            var previousInstance = Instance;
            Instance = null;
            OnUnregistered(previousInstance);
            return true;
        }

        /// <summary>
        /// Called after an instance is successfully registered.
        /// Override to add custom registration behavior.
        /// </summary>
        protected virtual void OnRegistered(T instance) { }

        /// <summary>
        /// Called after an instance is unregistered.
        /// Override to add custom unregistration behavior.
        /// </summary>
        protected virtual void OnUnregistered(T instance) { }
    }
}
