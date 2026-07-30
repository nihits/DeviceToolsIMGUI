using System.Collections.Generic;
using UnityEngine;

namespace YourCompany.NameSpace
{
    public static class DeviceHierarchyIMGUIComponentHandlerExternal
    {
        static List<Material> globalMaterials = new List<Material>();
        static List<Material> globalSharedMaterials = new List<Material>();

        public static void HandleComponent(this Renderer renderer)
        {
            if (renderer)
            {
                GUIStyle labelStyle = GUI.skin.label;

                List<Material> materials = new List<Material>();
                renderer.GetMaterials(materials);

                if (globalMaterials.Count < materials.Count)
                {
                    globalMaterials = new List<Material>(materials);
                }

                for (int materialIndex = 0; materialIndex < materials.Count; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material != null)
                    {
                        FontStyle oldFontStyle = labelStyle.fontStyle;
                        labelStyle.fontStyle = FontStyle.Bold;
                        GUILayout.Label("Material: " + material.name);
                        labelStyle.fontStyle = oldFontStyle;
                        if (material.shader != null)
                        {
                            GUILayout.Label("Shader: " + material.shader.name);
                        }
                        if (material.mainTexture != null)
                        {
                            GUILayout.Label("MainTex: " + material.mainTexture.name);
                        }

                        if (GUILayout.Button("-"))
                        {
                            materials.RemoveAt(materialIndex);
                            renderer.SetMaterials(materials);
                            return;
                        }
                    }
                }

                if (GUILayout.Button("Reset Materials"))
                {
                    renderer.SetMaterials(globalMaterials);
                }

                GUILayout.Space(labelStyle.fontSize / 2);

                List<Material> sharedMaterials = new List<Material>();
                renderer.GetSharedMaterials(sharedMaterials);

                if (globalSharedMaterials.Count < sharedMaterials.Count)
                {
                    globalSharedMaterials = new List<Material>(sharedMaterials);
                }

                for (int sharedMaterialIndex = 0; sharedMaterialIndex < sharedMaterials.Count; sharedMaterialIndex++)
                {
                    Material sharedMaterial = sharedMaterials[sharedMaterialIndex];
                    if (sharedMaterial != null)
                    {
                        FontStyle oldFontStyle = labelStyle.fontStyle;
                        labelStyle.fontStyle = FontStyle.Bold;
                        GUILayout.Label("smMaterial: " + sharedMaterial.name);
                        labelStyle.fontStyle = oldFontStyle;
                        if (sharedMaterial.shader != null)
                        {
                            GUILayout.Label("smShader: " + sharedMaterial.shader.name);
                        }
                        if (sharedMaterial.mainTexture != null)
                        {
                            GUILayout.Label("smMainTex: " + sharedMaterial.mainTexture.name);
                        }

                        if (GUILayout.Button("-"))
                        {
                            sharedMaterials.RemoveAt(sharedMaterialIndex);
                            renderer.SetSharedMaterials(sharedMaterials);
                            return;
                        }
                    }
                }

                if (GUILayout.Button("Reset Shared Materials"))
                {
                    renderer.SetSharedMaterials(globalSharedMaterials);
                }
            }
        }
    }
}


