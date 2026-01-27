using System;

namespace Framework.Services
{
    public interface IService
    {
        public ServiceData Data { get; }
        public bool Register();
        public bool Unregister();
    }


}