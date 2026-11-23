using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Advanced utility to extract embedded glTF materials and convert them to HDRP standard.
/// </summary>
public class ShaderFinderTool : EditorWindow
{
    [MenuItem("Tools/UAV Project/Extract and Fix All glTF Materials")]
    public static void ExtractAndFixGltfMaterials()
    {
        // Find all glTF and GLB files in the project
        string[] gltfGuids = AssetDatabase.FindAssets("t:Object");
        Shader hdrpLitShader = Shader.Find("HDRP/Lit");

        if (hdrpLitShader == null)
        {
            Debug.LogError("[Error] HDRP/Lit shader not found. Ensure your project is currently using HDRP.");
            return;
        }

        int processedModels = 0;
        int fixedMaterials = 0;

        foreach (string guid in gltfGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string extension = Path.GetExtension(path).ToLower();

            if (extension != ".gltf" && extension != ".glb") continue;

            processedModels++;
            
            // Load all sub-assets embedded inside the model file
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            string targetFolder = Path.GetDirectoryName(path) + "/Materials_" + Path.GetFileNameWithoutExtension(path);

            foreach (Object subAsset in subAssets)
            {
                if (subAsset is Material embeddedMat)
                {
                    // Check if the embedded material uses the broken glTFast package shaders
                    if (embeddedMat.shader != null && 
                        (embeddedMat.shader.name.Contains("glTF-pbrMetallicRoughness") || 
                         embeddedMat.shader.name.Contains("glTF/PbrMetallicRoughness")))
                    {
                        // Create external directory if it doesn't exist
                        if (!Directory.Exists(targetFolder))
                        {
                            Directory.CreateDirectory(targetFolder);
                            AssetDatabase.Refresh();
                        }

                        string newMatPath = $"{targetFolder}/{embeddedMat.name}.mat";
                        
                        // Extract by creating a fresh copy compatible with HDRP
                        Material extractedMat = new Material(hdrpLitShader);
                        extractedMat.CopyPropertiesFromMaterial(embeddedMat);
                        
                        // Copy main texture properties if available
                        if (embeddedMat.HasProperty("_BaseColorMap") && embeddedMat.GetTexture("_BaseColorMap") != null)
                        {
                            extractedMat.SetTexture("_BaseColorMap", embeddedMat.GetTexture("_BaseColorMap"));
                        }
                        else if (embeddedMat.HasProperty("_MainTex") && embeddedMat.GetTexture("_MainTex") != null)
                        {
                            extractedMat.SetTexture("_BaseColorMap", embeddedMat.GetTexture("_MainTex"));
                        }

                        AssetDatabase.CreateAsset(extractedMat, newMatPath);
                        fixedMaterials++;
                        
                        Debug.LogWarning($"[EXTRACTED & FIXED] Extracted embedded material '{embeddedMat.name}' from model to: {newMatPath}");
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"[Execution Complete] Scanned {processedModels} glTF/GLB models. Successfully extracted and fixed {fixedMaterials} materials to HDRP standard.");
    }
}