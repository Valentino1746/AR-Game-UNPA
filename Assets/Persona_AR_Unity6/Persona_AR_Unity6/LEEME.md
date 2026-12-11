# Persona AR · Unity 6 Universal 3D

Personaje low-poly que aparece de pie sobre la tarjeta **`Persona`** (número 3). Este paquete sigue la misma estructura que `Sol_AR_Unity6`, así que se instala de la misma manera. El Sol sigue funcionando igual.

## Qué trae

| Archivo | Contenido |
| --- | --- |
| `Assets/PersonaAR/Models/Persona_LowPoly.fbx` | Modelo de unos 1 560 triángulos, con caras planas. Tiene 3 partes: `Piernas`, `Torso` y `Cabeza` (la cabeza es hija del torso). Incluye la animación `Persona_Idle` de 6 s en bucle: se balancea un poco, respira y voltea la cabeza de un lado a otro. |
| `Assets/PersonaAR/Shaders/ColorPlano.shader` | Shader URP de color sólido con luz incluida. Se ve bien aunque la escena de AR no tenga luces. |
| `Assets/PersonaAR/Editor/InstalarPersonaAR.cs` | Agrega el menú **Tools → Persona AR**. Encuentra solo la carpeta donde la copiaste. |
| `Assets/PersonaAR/Scripts/MostrarPersona.cs` | Script de AR que muestra la persona cuando la cámara ve la tarjeta `Persona`. |
| `Assets/PersonaAR/Marcador/Marcador_Persona.png` | Imagen de la tarjeta, que se agrega a `MarcadoresUNPA`. |
| `Imprimir/Marcador_Persona.png` | La misma tarjeta, para imprimirla. |
| `Fuente/Persona_Editable.blend` | Archivo editable de Blender con el modelo y la animación. |
| `VistaPrevia/` | Renders de referencia hechos en Blender. |

## Instalación

1. Copia la carpeta **`Assets/PersonaAR`** del ZIP dentro de la carpeta **`Assets`** de tu proyecto. El instalador busca la carpeta solo, así que también funciona si queda dentro de otra.
2. En Unity ve a **Tools → Persona AR → 1 - Generar prefabs URP**. Se crea la carpeta `PersonaAR/Generado` con 8 materiales, el controlador `Persona_Ciclo` y dos prefabs:
   - `Persona_AR.prefab`: mide **8 cm** y se usa sobre la tarjeta.
   - `Persona_Visual.prefab`: mide **1.70 m** y se usa en escenas normales.
3. **Agrega el marcador a la biblioteca:**
   - Abre **`MarcadoresUNPA`** y pulsa **Add Image**.
   - Arrastra `PersonaAR/Marcador/Marcador_Persona.png` como textura.
   - En **Name** escribe exactamente **`Persona`**.
   - Activa **Specify Size** y escribe el **ancho real de la tarjeta impresa en metros**. Por ejemplo, para 10 cm escribe `0.1`. Mídela con una regla después de imprimirla.
4. **En la escena `AR_Sol`:**
   - Selecciona **XR Origin → Add Component → Mostrar Persona**.
   - Arrastra `Persona_AR.prefab` al campo **Prefab Persona**.
   - Deja `MostrarSol` como está.
   - **Tracked Image Prefab** sigue vacío.
5. Imprime `Imprimir/Marcador_Persona.png` al tamaño que pusiste en el paso 3. Haz **Build And Run** y apunta a la tarjeta.

## Prueba sin teléfono

Ve a **Tools → Persona AR → 2 - Crear escena de prueba**, abre `PersonaAR/Generado/Demo_Persona.unity` y pulsa **Play**. No agregues esa escena a la compilación de Android.

## Ajustes

- **Sale de espaldas:** en `MostrarPersona`, cambia **Giro Y** de `180` a `0`.
- **Muy grande o muy chico:** cambia la escala de `Persona_AR.prefab`. Por ejemplo, `2` lo hace del doble de tamaño. No cambies el ancho físico de la tarjeta en la biblioteca para eso.
- **Flota o se hunde:** ajusta **Altura Sobre Tarjeta** en `MostrarPersona`. Los pies ya están en la base, así que normalmente va en `0`.
- **Colores:** cambia el color de cada material (`MAT_Piel`, `MAT_Playera`, etc.) en `Generado`. **Fuerza de la luz** controla qué tanto se notan las caras planas.
- **Animación más lenta:** abre `Persona_Ciclo`, selecciona el estado **Reposo** y baja **Speed**.
- **Se ve rosa:** revisa que el proyecto use URP, que `ColorPlano.shader` esté en `PersonaAR/Shaders` y que estés usando el prefab generado, no el FBX directo.
- **No aparece:** revisa que el nombre en la biblioteca sea exactamente `Persona`, con mayúscula. Si es otro, cámbialo también en el campo **Nombre Marcador** del script.

## Notas

- La foto de la tarjeta se usa con permiso de la persona.
- Se verificó el FBX volviéndolo a importar en Blender 5.3: tiene la jerarquía, la animación de 144 frames y los pies en Y = 0. No se abrió Unity ni se compiló un APK en el entorno de creación.
- `MostrarPersona.cs` usa el evento `trackablesChanged` de AR Foundation 6, que es la versión que trae Unity 6.
