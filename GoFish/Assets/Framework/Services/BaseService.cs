using UnityEngine;
using System;

namespace Framework.Services
{
    public abstract class BaseService : MonoBehaviour, IService
    {
        [SerializeField] protected ServiceData _data;
        
        public virtual ServiceData Data
        {
            get => _data;
            protected set
            {
                Debug.Log ($"Setting Service Data on {transform.name}: {_data}");
                _data = value;
            }
        }

        public virtual bool Register()
        {
            if (_data != null)
            {
                _data.Register (this);
            }
            
           return Services.Register (this); 
        }

        public virtual bool Unregister()
        {
            if (_data != null)
            {
                _data.Unregister();
            }
            return Services.Unregister (this);
        }
        
        protected virtual void Awake() => Register();
        protected virtual void OnDestroy() => Unregister();
    }
}