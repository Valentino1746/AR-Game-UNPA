# Sol AR · Unity 6 Universal 3D

Modelo original para visualizar sobre la tarjeta `Sol` del proyecto de AR Foundation. No contiene archivos ni código del producto comercial que sirvió de referencia. El aspecto naranja es una visualización artística inspirada en imágenes solares de ultravioleta extremo, no una simulación científica ni un mapa observacional.

## Instalación rápida en tu proyecto

1. Descomprime el ZIP fuera de Unity. En el Explorador, copia la carpeta **`Assets/SolAR`** del ZIP dentro de **`Assets`** de tu proyecto, para obtener **`TuProyecto/Assets/SolAR`**. No copies la carpeta `Assets` dentro de otra carpeta de Unity ni cambies el nombre `SolAR`.
2. Vuelve a Unity y espera a que termine la importación. Ve a **Tools → Sol AR → 1 - Generar prefabs URP**. El menú configura la importación FBX y genera los materiales, el Animator Controller y dos prefabs en **`Assets/SolAR/Generado`**.
3. En la escena **`AR_Sol`**, selecciona **XR Origin → Mostrar Sol**. Arrastra **`Assets/SolAR/Generado/Sol_AR.prefab`** al campo **Prefab Cubo** del script `MostrarSol`. No tienes que reescribir el script. El campo se llama así por el prototipo, pero admite el prefab del Sol. No lo asignes a **Tracked Image Prefab**.
4. Mantén **`MarcadoresUNPA`** en **Serialized Library** de **AR Tracked Image Manager**, la imagen con nombre **`Sol`** y **Tracked Image Prefab** vacío. Conserva el desplazamiento local de `0.02f` en Y si aún usas el diámetro AR de 4 cm. Esto coloca la base aproximada de la fotosfera sobre la tarjeta. La corona y las prominencias pueden sobrepasar el disco.
5. Guarda la escena. Prueba en el Android compatible con tu flujo de **Build And Run**. La cámara debe aparecer incluso sin tarjeta. El Sol aparece cuando el script detecta el marcador en estado **Tracking**.

## Prueba sin el teléfono

Después de generar los prefabs, puedes elegir **Tools → Sol AR → 2 - Crear escena de prueba**. Abre **`Assets/SolAR/Generado/Demo_Sol.unity`** en el editor y pulsa **Play**. Esta escena muestra el Sol sin AR, con cámara ortográfica y fondo oscuro. No la agregues a la compilación Android si quieres que la app inicie en `AR_Sol`.

## Qué está en el FBX y qué aporta Unity

| Archivo o recurso | Contenido |
| --- | --- |
| `Assets/SolAR/Models/Sol_Animado.fbx` | FBX binario 7.4. Incluye UV, geometría de la fotosfera, corona y 14 grupos de prominencias, además de la animación de sus transformaciones. |
| `Sol_Rotacion_Llamaradas` | Toma dentro del FBX a 24 fps. Una vuelta de 360° y expansión/contracción radial de las prominencias en 36 segundos. El instalador activa el bucle. |
| `Textures/Fotosfera_2048.png` | Mapa equirectangular de color de 2048 × 1024, importado como sRGB. |
| `Textures/Actividad_2048.png` | Mapa lineal de 2048 × 1024. Controla la actividad, el brillo y el flujo superficial. |
| `Shaders/Fotosfera.shader` | Material autoiluminado, actividad luminosa animada y contraste hacia el borde. |
| `Shaders/Plasma.shader` | Emisión aditiva con pulsos que recorren los filamentos. |
| `Shaders/Corona.shader` y `SolComun.hlsl` | Halo aditivo con caída radial y código compartido para URP. |
| `Editor/InstalarSolAR.cs` | Generador de los materiales, prefabs y controlador. Solo se ejecuta en el editor. |
| `Generado/Sol_AR.prefab` | Se crea en Unity con un diámetro de fotosfera de 4 cm; listo para asignar al script `MostrarSol`. |
| `Generado/Sol_Visual.prefab` | Se crea en Unity con diámetro de 2 m; útil para escenas normales. |
| `Generado/Sol_Ciclo.controller` | Se crea en Unity y reproduce la toma del FBX automáticamente. |
| `Fuente/Sol_Editable.blend` | Escena fuente de Blender con geometría, materiales de previsualización y animación editable. |
| `VistaPrevia/` | Una imagen y un video de referencia renderizados en Blender. El video reproduce la vuelta completa a triple velocidad. El aspecto exacto en Unity depende de URP y de la pantalla. |

El FBX almacena el movimiento de los objetos, **no** el shader de Unity. Para obtener el aspecto completo en Unity, importa toda la carpeta `SolAR`, no solo el FBX. No requiere HDRP, Vuforia, VFX Graph, Bloom ni Assets de terceros. Bloom en URP es opcional y no se activa desde el instalador.

## Ajustes prácticos

- Ajusta **Intensidad** o **Movimiento de superficie** en `MAT_Fotosfera`, **Intensidad del plasma** en `MAT_Plasma` y **Intensidad de la corona** en `MAT_Corona`. Los dos prefabs comparten estos materiales.
- Para una vuelta más lenta en Unity, selecciona el estado **Ciclo Solar** en el Animator Controller y reduce **Speed**. Con `0.5`, la toma geométrica tarda 72 s; la velocidad del shader de plasma se ajusta por separado.
- Para cambiar el diámetro en AR, ajusta la escala del prefab y pon el Y local del script aproximadamente en la mitad del diámetro de la fotosfera. No cambies el ancho físico del marcador en la biblioteca para hacer más grande el modelo.
- Si el Sol aparece rosa, verifica que el proyecto sea URP, que el archivo `SolComun.hlsl` esté junto a los shaders y que usas el prefab generado. Consulta los errores de compilación de shader de la consola antes de cambiar el FBX.
- Si la cámara es negra incluso sin marcador, verifica primero la sesión y el fondo de AR. Este modelo no configura el permiso de cámara ni el renderer usado por ARCore.

## Verificación y fuentes

Se exportó e importó de nuevo el FBX en Blender 4.3.2 para verificar jerarquía, UV y animación. Se confirmó la vuelta completa de 36 s y el pulso geométrico de los arcos. El paquete está preparado para Unity 6 Universal 3D, pero no se ejecutó Unity ni se compiló un APK en el entorno de creación.

- Referencia visual y de alcance: [Planets HDRP, Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/sci-fi/planets-hdrp-245357#description).
- Integración: [AR Tracked Image Manager, documentación de Unity](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.2/manual/features/image-tracking/artrackedimagemanager.html).
