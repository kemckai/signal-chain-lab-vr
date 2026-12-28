using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace SignalChainLabVR
{
    public static class ModelLoader
    {
        public static async Task<bool> TryInstantiate(string fileName, Transform parent)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Models", fileName);
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                byte[] data = File.ReadAllBytes(path);
                var gltf = new GltfImport();
                bool loaded = await gltf.LoadGltfBinary(data, new Uri(path));
                if (!loaded) return false;
                return await gltf.InstantiateMainSceneAsync(parent);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Signal Chain Lab VR: could not load " + fileName + " (" + ex.Message + ")");
                return false;
            }
        }
    }
}
