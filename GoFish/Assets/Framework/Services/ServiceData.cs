using Framework.Data;
using UnityEngine;

namespace Framework.Services
{
    [CreateAssetMenu(fileName = "New Service Data", menuName = "Framework/Service Data", order = 0)]
    public class ServiceData : DataAsset<IService>
    {
        
    }
}
