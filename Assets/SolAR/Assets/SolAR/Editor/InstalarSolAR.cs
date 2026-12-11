using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SolAR.Editor
{
    internal static class InstalarSolAR
    {
        // private const string Raiz = "Assets/SolAR";
        private const string Raiz = "Assets/SolAR/Assets/SolAR";
        private const string Salida = Raiz + "/Generado";
        private const string RutaModelo = Raiz + "/Models/Sol_Animado.fbx";
        private const string RutaAR = Salida + "/Sol_AR.prefab";
        private const string RutaVisual = Salida + "/Sol_Visual.prefab";

        [MenuItem("Tools/Sol AR/1 - Generar prefabs URP")]
        private static void Generar()
        {
            try
            {
                if (!AssetDatabase.IsValidFolder(Salida))
                    AssetDatabase.CreateFolder(Raiz, "Generado");

                var fotosfera = BuscarShader("Fotosfera");
                var plasma = BuscarShader("Plasma");
                var corona = BuscarShader("Corona");
                var color = CargarTextura("Fotosfera_2048", true);
                var actividad = CargarTextura("Actividad_2048", false);

                var modelo = PrepararModelo(out AnimationClip clip);
                var materialFotosfera = MaterialPara("MAT_Fotosfera", fotosfera);
                materialFotosfera.SetTexture("_Surface", color);
                materialFotosfera.SetTexture("_Activity", actividad);
                EditorUtility.SetDirty(materialFotosfera);
                var materialPlasma = MaterialPara("MAT_Plasma", plasma);
                var materialCorona = MaterialPara("MAT_Corona", corona);
                var controlador = ControladorPara(clip);

                CrearPrefab(RutaVisual, "Sol_Visual", 2f, modelo, controlador,
                    materialFotosfera, materialPlasma, materialCorona);
                CrearPrefab(RutaAR, "Sol_AR", 0.04f, modelo, controlador,
                    materialFotosfera, materialPlasma, materialCorona);
                AssetDatabase.SaveAssets();

                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(RutaAR);
                EditorGUIUtility.PingObject(Selection.activeObject);
                Debug.Log("Sol AR: prefabs listos en " + Salida +
                    ". Asigna Sol_AR al campo Prefab Cubo de MostrarSol.");
            }
            catch (Exception error)
            {
                Debug.LogError("Sol AR: no se pudo terminar la instalación. " + error);
            }
        }

        private static Shader BuscarShader(string nombre)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                Raiz + "/Shaders/" + nombre + ".shader");
            if (shader == null)
                throw new InvalidOperationException("No se encontró el shader " + nombre
                    + ". Comprueba que copiaste Assets/SolAR completo.");
            return shader;
        }

        private static Texture2D CargarTextura(string nombre, bool srgb)
        {
            var path = Raiz + "/Textures/" + nombre + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp))
                throw new InvalidOperationException("Falta la textura " + path);

            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.mipmapEnabled = true;
            imp.wrapModeU = TextureWrapMode.Repeat;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject PrepararModelo(out AnimationClip clip)
        {
            if (!(AssetImporter.GetAtPath(RutaModelo) is ModelImporter imp))
                throw new InvalidOperationException("No se encontró el FBX " + RutaModelo);

            imp.importAnimation = true;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.importCameras = false;
            imp.importLights = false;
            imp.optimizeGameObjects = false;
            imp.preserveHierarchy = true;
            imp.SaveAndReimport();

            imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            var clips = imp.defaultClipAnimations;
            if (clips.Length == 0)
                throw new InvalidOperationException("Unity no encontró la toma de animación del FBX.");
            clips[0].name = "Sol_Rotacion_Llamaradas";
            clips[0].loopTime = true;
            clips[0].loopPose = false;
            imp.clipAnimations = clips;
            imp.SaveAndReimport();

            clip = AssetDatabase.LoadAllAssetsAtPath(RutaModelo)
                .OfType<AnimationClip>()
                .FirstOrDefault(a => a.name == "Sol_Rotacion_Llamaradas");
            if (clip == null || clip.length <= 0f)
                throw new InvalidOperationException("No se pudo importar el clip solar.");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            if (model == null)
                throw new InvalidOperationException("Unity no pudo leer el modelo solar.");
            return model;
        }

        private static Material MaterialPara(string nombre, Shader shader)
        {
            var path = Salida + "/" + nombre + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
                return mat;
            }
            mat = new Material(shader) { name = nombre };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static AnimatorController ControladorPara(AnimationClip clip)
        {
            var path = Salida + "/Sol_Ciclo.controller";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ac == null)
                ac = AnimatorController.CreateAnimatorControllerAtPath(path);

            var sm = ac.layers[0].stateMachine;
            var st = sm.states.Select(s => s.state)
                .FirstOrDefault(s => s.name == "Ciclo Solar");
            if (st == null)
                st = sm.AddState("Ciclo Solar");
            st.motion = clip;
            sm.defaultState = st;
            EditorUtility.SetDirty(st);
            EditorUtility.SetDirty(sm);
            return ac;
        }

        private static void CrearPrefab(string ruta, string nombre, float diametro,
            GameObject modelo, RuntimeAnimatorController controller,
            Material fotosfera, Material plasma, Material corona)
        {
            var root = new GameObject(nombre);
            try
            {
                // Objeto temporal. Se guarda como prefab y no queda en la escena.
                var obj = UnityEngine.Object.Instantiate(modelo, root.transform, false);
                obj.name = "ModeloFBX";
                Renderer disco = null;
                foreach (var rend in obj.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (rend.name == "Fotosfera")
                    {
                        rend.sharedMaterial = fotosfera;
                        disco = rend;
                    }
                    else if (rend.name == "Corona")
                        rend.sharedMaterial = corona;
                    else if (rend.name.StartsWith("Llamarada_", StringComparison.Ordinal))
                        rend.sharedMaterial = plasma;

                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }
                if (disco == null)
                    throw new InvalidOperationException("El FBX no contiene la malla Fotosfera.");

                float anchoOriginal = Mathf.Max(disco.bounds.size.x, disco.bounds.size.y,
                                               disco.bounds.size.z);
                if (anchoOriginal <= 0f)
                    throw new InvalidOperationException("La malla solar tiene un tamaño inválido.");

                root.transform.localScale = Vector3.one * (diametro / anchoOriginal);
                // var animator = obj.GetComponent<Animator>() ?? obj.AddComponent<Animator>();
                if (!obj.TryGetComponent<Animator>(out var animator))
                {
                    animator = obj.AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (PrefabUtility.SaveAsPrefabAsset(root, ruta) == null)
                    throw new InvalidOperationException("No se pudo guardar " + ruta);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/Sol AR/2 - Crear escena de prueba")]
        private static void CrearDemo()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaVisual);
            if (prefab == null)
            {
                Debug.LogWarning("Sol AR: ejecuta primero Tools > Sol AR > 1 - Generar prefabs URP.");
                return;
            }

            string ruta = Salida + "/Demo_Sol.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) != null)
            {
                Debug.Log("Sol AR: abre la escena de prueba existente en " + ruta);
                return;
            }

            Scene anterior = SceneManager.GetActiveScene();
            Scene demo = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(demo);
            try
            {
                PrefabUtility.InstantiatePrefab(prefab, demo);
                var cam = new GameObject("Camara de demostracion").AddComponent<Camera>();
                cam.transform.position = new Vector3(4.1f, 2.35f, -6.5f);
                cam.transform.LookAt(Vector3.zero);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.009f, 0.012f, 0.023f);
                cam.orthographic = true;
                cam.orthographicSize = 1.37f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 30f;
                cam.allowHDR = true;
                EditorSceneManager.SaveScene(demo, ruta);
                Debug.Log("Sol AR: abre " + ruta + " como escena independiente y pulsa Play.");
            }
            finally
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(demo, true);
            }
        }
    }
}