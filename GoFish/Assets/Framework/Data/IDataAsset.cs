using System;

namespace Framework.Data
{
    /// <summary>
    /// Non-generic interface for DataAsset, enabling editor tooling
    /// to work with all data assets without knowing generic type parameters.
    /// </summary>
    public interface IDataAsset
    {
        /// <summary>
        /// The registered instance (boxed).
        /// </summary>
        object Instance { get; }

        /// <summary>
        /// The runtime type of the registered instance.
        /// </summary>
        Type InstanceType { get; }

        /// <summary>
        /// Registers an instance with this data asset.
        /// </summary>
        bool Register(object instance);

        /// <summary>
        /// Unregisters the current instance.
        /// </summary>
        bool Unregister();
    }
}
