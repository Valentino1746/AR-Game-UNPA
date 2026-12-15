# Persona2 AR · Unity 6 Universal 3D

Personaje low-poly que aparece de pie sobre la tarjeta **`Persona2`** (número 4). El paquete tiene la misma estructura que `Persona_AR_Unity6` y se instala igual. Los nombres de las clases, el shader y el menú son distintos, así que funciona junto con `Persona` y el Sol.

## Qué trae

| Archivo | Contenido |
| --- | --- |
| `Assets/Persona2AR/Models/Persona2_LowPoly.fbx` | Modelo de unos 7 300 triángulos, con caras planas. Tiene 7 partes: `Piernas`, `Torso`, `Cabeza`, `Brazo_I`/`Brazo_D` y `Antebrazo_I`/`Antebrazo_D`. La cabeza y los brazos cuelgan del torso. Incluye la animación `Persona2_Idle` de 6 s en bucle: respira, se balancea, mueve un poco los brazos y voltea la cabeza a cada lado. |
| `Assets/Persona2AR/Shaders/ColorPlano2.shader` | Shader URP de color sólido con luz incluida (`Persona2AR/ColorPlano`). |
| `Assets/Persona2AR/Editor/InstalarPersona2AR.cs` | Agrega el menú **Tools → Persona2 AR**. |
| `Assets/Persona2AR/Scripts/MostrarPersona2.cs` | Script de AR que muestra la persona cuando la cámara ve la tarjeta `Persona2`. |
| `Assets/Persona2AR/Marcador/Marcador_Persona2.png` | Imagen de la tarjeta, que se agrega a `MarcadoresUNPA`. |
| `Imprimir/Marcador_Persona2.png` | La misma tarjeta, para imprimirla. |
| `Fuente/Persona2_Editable.blend` | Archivo editable de Blender 5.3 con el modelo y la animación. |
| `Fuente/crear_persona2.py` | Script que genera el modelo desde cero: `blender --background --python crear_persona2.py -- <carpeta>`. |
| `VistaPrevia/` | Renders de referencia hechos en Blender. |

## Detalles del modelo

- Cabello rizado hecho con rizos facetados, lentes negros rectangulares con patas, cejas, ojos, nariz, labios, orejas y patillas.
- Playera gris azulada con estampado "KEEP RUNNING" en amarillo y figuras de colores (sin personajes).
- Pants jogger negro con puño en el tobillo y cordón, y crocs negros con suela gris, hoyitos y correa.
- 14 materiales: `MAT_Piel`, `MAT_Playera`, `MAT_Pantalon`, `MAT_Cordon`, `MAT_Crocs`, `MAT_Suela`, `MAT_Cabello`, `MAT_Lentes`, `MAT_Ojos`, `MAT_Blanco`, `MAT_Labios`, `MAT_Amarillo`, `MAT_Turquesa` y `MAT_Rosa`.

## Instalación

1. Copia la carpeta **`Assets/Persona2AR`** del ZIP dentro de la carpeta **`Assets`** de tu proyecto.
2. En Unity ve a **Tools → Persona2 AR → 1 - Generar prefabs URP**. Se crea `Persona2AR/Generado` con 14 materiales, el controlador `Persona2_Ciclo` y dos prefabs:
   - `Persona2_AR.prefab`: mide **8 cm** y se usa sobre la tarjeta.
   - `Persona2_Visual.prefab`: mide **1.75 m** y se usa en escenas normales.
3. **Agrega el marcador a la biblioteca:**
   - Abre **`MarcadoresUNPA`** y pulsa **Add Image**.
   - Arrastra `Persona2AR/Marcador/Marcador_Persona2.png` como textura.
   - En **Name** escribe exactamente **`Persona2`**.
   - Activa **Specify Size** y escribe el **ancho real de la tarjeta impresa en metros** (10 cm = `0.1`).
4. **En la escena `AR_Sol`:**
   - Selecciona **XR Origin → Add Component → Mostrar Persona2**.
   - Arrastra `Persona2_AR.prefab` al campo **Prefab Persona**.
   - Deja `MostrarSol` y `MostrarPersona` como están.
5. Imprime `Imprimir/Marcador_Persona2.png` al tamaño que pusiste en el paso 3. Haz **Build And Run** y apunta a la tarjeta.

## Prueba sin teléfono

Ve a **Tools → Persona2 AR → 2 - Crear escena de prueba**, abre `Persona2AR/Generado/Demo_Persona2.unity` y pulsa **Play**. No agregues esa escena a la compilación de Android.

## Ajustes

Son los mismos que en `Persona`:

- **Sale de espaldas:** en `MostrarPersona2`, cambia **Giro Y** de `180` a `0`.
- **Muy grande o muy chico:** cambia la escala de `Persona2_AR.prefab`.
- **Flota o se hunde:** ajusta **Altura Sobre Tarjeta**.
- **Colores:** cambia el color de cada material en `Generado`.
- **Se ve rosa:** revisa que el proyecto use URP y que estés usando el prefab generado.

## Notas

- La foto de la tarjeta debe usarse con permiso de la persona.
- Se verificó el FBX volviéndolo a importar en Blender 5.3: tiene la jerarquía de 7 partes, la animación de 144 frames y los pies en Y = 0. No se abrió Unity ni se compiló un APK en el entorno de creación.
