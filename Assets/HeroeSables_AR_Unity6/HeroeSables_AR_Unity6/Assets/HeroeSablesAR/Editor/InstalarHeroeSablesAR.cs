using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeroeSablesAR.Editor
{
    internal static class InstalarHeroeSablesAR
    {
        // La carpeta raíz se busca sola a partir del FBX.
        // Funciona en "Assets/HeroeSablesAR" y también dentro de otra carpeta.
        private static string Raiz;
        private static string Salida;
        private static string RutaModelo;
        private static string RutaAR;
        private static string RutaVisual;

        private const string NombreModelo = "HeroeSablesAR";
        private const float AlturaModelo = 1.85f;   // si no se puede medir el cuerpo

        // Clips que se repiten en bucle. Los demás se reproducen una sola vez.
        private static readonly string[] ClipsEnBucle = { "Idle", "Walk", "Run" };
        private static readonly string[] ClipsNecesarios = { "Idle", "Walk", "Run", "Jump", "Attack", "Death" };

        // Material del FBX -> color, y si brilla solo (la hoja del sable).
        private struct DatosMaterial
        {
            public Color color;
            public float brilloPropio;
            public DatosMaterial(string hex, float brillo = 0f)
            {
                ColorUtility.TryParseHtmlString(hex, out color);
                brilloPropio = brillo;
            }
        }

        private static readonly Dictionary<string, DatosMaterial> Materiales = new Dictionary<string, DatosMaterial>
        {
            { "Skin",      new DatosMaterial("#D9A07A") },
            { "Stubble",   new DatosMaterial("#BF8F72") },
            { "Hair",      new DatosMaterial("#1B1613") },
            { "Shirt",     new DatosMaterial("#FFFFFF") },   // usa la textura de rayas
            { "ShirtTrim", new DatosMaterial("#1E2A4A") },
            { "Pants",     new DatosMaterial("#1D2643") },
            { "Shoes",     new DatosMaterial("#2A2C31") },
            { "Sole",      new DatosMaterial("#A39E98") },
            { "Watch",     new DatosMaterial("#17181A") },
            { "WatchFace", new DatosMaterial("#3A3F47") },
            { "Glasses",   new DatosMaterial("#101010") },
            { "EyeWhite",  new DatosMaterial("#F4F0EA") },
            { "Iris",      new DatosMaterial("#3B2416") },
            { "Mouth",     new DatosMaterial("#8C4A3E") },
            { "Brow",      new DatosMaterial("#1B1613") },
            { "HiltMetal", new DatosMaterial("#A3A7AD") },
            { "HiltDark",  new DatosMaterial("#202224") },
            { "Blade",     new DatosMaterial("#8CFF96", 1f) },   // verde brillante, sin sombra
        };

        [MenuItem("Tools/HeroeSables AR/1 - Generar prefabs URP")]
        private static void Generar()
        {
            try
            {
                BuscarRutas();

                if (!AssetDatabase.IsValidFolder(Salida))
                    AssetDatabase.CreateFolder(Raiz, "Generado");

                var shader = BuscarShader("ColorLuzHeroe");
                var modelo = PrepararModelo(out Dictionary<string, AnimationClip> clips);
                var rayas = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Textures/Heroe_Shirt_Stripes.png");

                var materiales = new Dictionary<string, Material>();
                foreach (var par in Materiales)
                {
                    var mat = MaterialPara("Heroe_" + par.Key, shader);
                    mat.SetColor("_BaseColor", par.Value.color);
                    mat.SetFloat("_BrilloPropio", par.Value.brilloPropio);
                    mat.SetTexture("_BaseMap", par.Key == "Shirt" ? rayas : null);
                    EditorUtility.SetDirty(mat);
                    materiales[par.Key] = mat;
                }

                var controlador = ControladorPara(clips);

                // HeroeSables_Visual mide 1.85 m (escenas normales, con control de teclado)
                // HeroeSables_AR mide 8 cm (encima de la tarjeta)
                CrearPrefab(RutaVisual, "HeroeSables_Visual", 1.85f, modelo, controlador, materiales, true);
                CrearPrefab(RutaAR, "HeroeSables_AR", 0.08f, modelo, controlador, materiales, false);
                AssetDatabase.SaveAssets();

                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(RutaAR);
                EditorGUIUtility.PingObject(Selection.activeObject);
                Debug.Log("HeroeSables AR: prefabs listos en " + Salida +
                    ". Asigna HeroeSables_AR al campo Prefab Heroe de MostrarHeroeSables.");
            }
            catch (Exception error)
            {
                Debug.LogError("HeroeSables AR: no se pudo terminar la instalación. " + error);
            }
        }

        private static void BuscarRutas()
        {
            // Nombre exacto, para no confundirlo con el paquete HeroeSables original
            RutaModelo = AssetDatabase.FindAssets(NombreModelo + " t:Model")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(r => Path.GetFileNameWithoutExtension(r) == NombreModelo);
            if (RutaModelo == null)
                throw new InvalidOperationException("No se encontró " + NombreModelo
                    + ".fbx. Comprueba que copiaste la carpeta HeroeSablesAR completa.");

            // Ejemplo: Assets/HeroeSablesAR/Models/HeroeSablesAR.fbx
            string carpetaModels = Path.GetDirectoryName(RutaModelo).Replace("\\", "/");
            Raiz = Path.GetDirectoryName(carpetaModels).Replace("\\", "/");

            Salida = Raiz + "/Generado";
            RutaAR = Salida + "/HeroeSables_AR.prefab";
            RutaVisual = Salida + "/HeroeSables_Visual.prefab";
        }

        private static Shader BuscarShader(string nombre)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                Raiz + "/Shaders/" + nombre + ".shader");
            if (shader == null)
                throw new InvalidOperationException("No se encontró el shader " + nombre
                    + ". Comprueba que copiaste la carpeta HeroeSablesAR completa.");
            return shader;
        }

        private static GameObject PrepararModelo(out Dictionary<string, AnimationClip> clips)
        {
            if (!(AssetImporter.GetAtPath(RutaModelo) is ModelImporter imp))
                throw new InvalidOperationException("No se encontró el FBX " + RutaModelo);

            // El FBX ya viene en metros, mirando hacia +Z y en pose T
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = true;
            // Esqueleto Humanoid: los huesos ya usan los nombres de Unity (Hips, Spine...)
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.SaveAndReimport();

            imp = (ModelImporter)AssetImporter.GetAtPath(RutaModelo);
            var ajustes = imp.defaultClipAnimations;
            if (ajustes.Length == 0)
                throw new InvalidOperationException("Unity no encontró las animaciones del FBX.");
            foreach (var clip in ajustes)
            {
                // En el FBX los clips se llaman "Heroe|Walk"; nos quedamos con "Walk"
                string nombre = clip.takeName;
                int barra = nombre.LastIndexOf('|');
                if (barra >= 0) nombre = nombre.Substring(barra + 1);
                clip.name = nombre;

                bool enBucle = Array.IndexOf(ClipsEnBucle, nombre) >= 0;
                clip.loopTime = enBucle;
                clip.loopPose = enBucle;

                // Animaciones "en el sitio": el movimiento de la cadera se queda en la pose
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = ajustes;
            imp.SaveAndReimport();

            var todo = AssetDatabase.LoadAllAssetsAtPath(RutaModelo);
            var avatar = todo.OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman || !avatar.isValid)
                Debug.LogWarning("HeroeSables AR: el Avatar Humanoid no quedó válido. Abre el FBX > Rig > Configure " +
                    "y revisa que los huesos estén asignados.");

            clips = todo.OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .GroupBy(c => c.name)
                .ToDictionary(g => g.Key, g => g.First());
            foreach (string nombre in ClipsNecesarios)
            {
                if (!clips.ContainsKey(nombre))
                    throw new InvalidOperationException("No se pudo importar la animación " + nombre + ".");
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
            if (model == null)
                throw new InvalidOperationException("Unity no pudo leer el modelo.");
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

        // Mismos estados y parámetros que el paquete original:
        // Speed (float), Jump / Attack / Die (triggers)
        private static AnimatorController ControladorPara(Dictionary<string, AnimationClip> clips)
        {
            var path = Salida + "/HeroeSables_Ciclo.controller";
            AssetDatabase.DeleteAsset(path);   // se rehace limpio cada vez
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);

            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;

            // Locomoción: Idle -> Walk -> Run según la velocidad (m/s). En AR se queda en Idle.
            var locomocion = ac.CreateBlendTreeInController("Locomotion", out BlendTree arbol, 0);
            arbol.blendType = BlendTreeType.Simple1D;
            arbol.blendParameter = "Speed";
            arbol.useAutomaticThresholds = false;
            arbol.AddChild(clips["Idle"], 0f);
            arbol.AddChild(clips["Walk"], 1.5f);
            arbol.AddChild(clips["Run"], 4.5f);
            sm.defaultState = locomocion;

            var salto = sm.AddState("Jump", new Vector3(300, 0, 0));
            salto.motion = clips["Jump"];
            var ataque = sm.AddState("Attack", new Vector3(300, 100, 0));
            ataque.motion = clips["Attack"];
            var muerte = sm.AddState("Death", new Vector3(300, 200, 0));
            muerte.motion = clips["Death"];

            TransicionConTrigger(locomocion, salto, "Jump");
            TransicionAlTerminar(salto, locomocion);
            TransicionConTrigger(locomocion, ataque, "Attack");
            TransicionAlTerminar(ataque, locomocion);

            // Desde cualquier estado -> Muerte (se queda ahí)
            var aMuerte = sm.AddAnyStateTransition(muerte);
            aMuerte.AddCondition(AnimatorConditionMode.If, 0, "Die");
            aMuerte.hasExitTime = false;
            aMuerte.duration = 0.1f;
            aMuerte.canTransitionToSelf = false;

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static void TransicionConTrigger(AnimatorState desde, AnimatorState hacia, string trigger)
        {
            var t = desde.AddTransition(hacia);
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.hasExitTime = false;
            t.duration = 0.1f;
        }

        private static void TransicionAlTerminar(AnimatorState desde, AnimatorState hacia)
        {
            var t = desde.AddTransition(hacia);
            t.hasExitTime = true;
            t.exitTime = 0.9f;
            t.duration = 0.15f;
        }

        private static void CrearPrefab(string ruta, string nombre, float altura,
            GameObject modelo, RuntimeAnimatorController controller,
            Dictionary<string, Material> materiales, bool conControlDeTeclado)
        {
            var root = new GameObject(nombre);
            try
            {
                // Objeto temporal. Se guarda como prefab y no queda en la escena.
                var obj = UnityEngine.Object.Instantiate(modelo, root.transform, false);
                obj.name = "ModeloFBX";

                float alturaCuerpo = 0f;
                foreach (var rend in obj.GetComponentsInChildren<Renderer>(true))
                {
                    // Cambiar cada material del FBX por el nuestro con el mismo nombre
                    var nuevos = rend.sharedMaterials;
                    for (int i = 0; i < nuevos.Length; i++)
                    {
                        if (nuevos[i] != null && materiales.ContainsKey(nuevos[i].name))
                            nuevos[i] = materiales[nuevos[i].name];
                    }
                    rend.sharedMaterials = nuevos;

                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;

                    if (rend is SkinnedMeshRenderer piel)
                    {
                        // Que no desaparezca al saltar o al caer (sus límites cambian con la animación)
                        piel.updateWhenOffscreen = true;
                        // Se mide solo el cuerpo: los sables sobresalen y harían al héroe más chico
                        if (rend.name == "Heroe_Body")
                            alturaCuerpo = rend.bounds.size.y;
                    }
                }

                if (alturaCuerpo < 1.2f || alturaCuerpo > 2.5f)
                    alturaCuerpo = AlturaModelo;

                // Los pies del modelo ya están en Y = 0, así que solo se escala
                root.transform.localScale = Vector3.one * (altura / alturaCuerpo);

                if (!obj.TryGetComponent<Animator>(out var animator))
                {
                    animator = obj.AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (conControlDeTeclado)
                {
                    var cc = root.AddComponent<CharacterController>();
                    cc.center = new Vector3(0f, 0.94f, 0f);
                    cc.height = 1.84f;
                    cc.radius = 0.3f;
                    root.AddComponent<HeroeSablesControlDemo>();
                }

                if (PrefabUtility.SaveAsPrefabAsset(root, ruta) == null)
                    throw new InvalidOperationException("No se pudo guardar " + ruta);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/HeroeSables AR/2 - Crear escena de prueba")]
        private static void CrearDemo()
        {
            BuscarRutas();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaVisual);
            if (prefab == null)
            {
                Debug.LogWarning("HeroeSables AR: ejecuta primero Tools > HeroeSables AR > 1 - Generar prefabs URP.");
                return;
            }

            string ruta = Salida + "/Demo_HeroeSables.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) != null)
            {
                Debug.Log("HeroeSables AR: abre la escena de prueba existente en " + ruta);
                return;
            }

            // Piso con el mismo shader, para que se vea aunque no haya luces
            var matPiso = MaterialPara("Heroe_Piso", BuscarShader("ColorLuzHeroe"));
            matPiso.SetColor("_BaseColor", new Color(0.42f, 0.45f, 0.55f));
            matPiso.SetFloat("_Luz", 0f);
            EditorUtility.SetDirty(matPiso);
            AssetDatabase.SaveAssets();

            Scene anterior = SceneManager.GetActiveScene();
            Scene demo = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(demo);
            try
            {
                var heroe = (GameObject)PrefabUtility.InstantiatePrefab(prefab, demo);

                var piso = GameObject.CreatePrimitive(PrimitiveType.Plane);
                piso.name = "Piso";
                piso.transform.localScale = new Vector3(5f, 1f, 5f);
                piso.GetComponent<MeshRenderer>().sharedMaterial = matPiso;

                var cam = new GameObject("Camara de demostracion").AddComponent<Camera>();
                cam.tag = "MainCamera";   // el control de prueba camina según la cámara
                cam.transform.position = new Vector3(0f, 2.2f, -4f);
                cam.transform.LookAt(new Vector3(0f, 1.2f, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.30f, 0.33f, 0.42f);
                cam.fieldOfView = 40f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 60f;
                cam.gameObject.AddComponent<HeroeSablesCamaraSeguir>().objetivo = heroe.transform;

                EditorSceneManager.SaveScene(demo, ruta);
                Debug.Log("HeroeSables AR: abre " + ruta + " como escena independiente y pulsa Play. " +
                    "WASD camina, Shift corre, Espacio salta, clic o J ataca, K muere, R revive.");
            }
            finally
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(demo, true);
            }
        }
    }
}
