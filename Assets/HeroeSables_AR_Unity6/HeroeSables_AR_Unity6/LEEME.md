# HeroeSables AR · Unity 6 Universal 3D

Héroe de sables verdes que aparece de pie sobre la tarjeta **`HeroeSables`** (número 5). El paquete tiene la misma estructura que `Sol_AR_Unity6`, `Persona_AR_Unity6` y `Persona2_AR_Unity6`, y se instala igual. Los nombres de las clases, el shader y el menú son propios, así que funciona junto con los demás y también junto con el paquete original `HeroeSables`.

## Qué trae

| Archivo | Contenido |
| --- | --- |
| `Assets/HeroeSablesAR/Models/HeroeSablesAR.fbx` | Personaje de ~9 600 triángulos más ~420 cada sable, con esqueleto **Humanoid** de 22 huesos y 6 animaciones: `Idle`, `Walk`, `Run`, `Jump`, `Attack` y `Death` (30 fps, en el sitio). Mallas: `Heroe_Body`, `Saber_R` y `Saber_L`. |
| `Assets/HeroeSablesAR/Textures/Heroe_Shirt_Stripes.png` | Rayas de la playera. |
| `Assets/HeroeSablesAR/Shaders/ColorLuzHeroe.shader` | Shader URP (`HeroeSablesAR/ColorLuz`) de color o textura con luz incluida. Se ve bien aunque la escena de AR no tenga luces. Con **Brillo propio** en 1 ignora la luz: así brilla la hoja de los sables sin necesitar Bloom. |
| `Assets/HeroeSablesAR/Editor/InstalarHeroeSablesAR.cs` | Agrega el menú **Tools → HeroeSables AR**. Configura el FBX (Humanoid y clips) y genera materiales, Animator y prefabs. |
| `Assets/HeroeSablesAR/Scripts/MostrarHeroeSables.cs` | Script de AR: muestra al héroe cuando la cámara ve la tarjeta `HeroeSables`. Al tocar la pantalla ataca, y cada 8 s ataca o salta solo. |
| `Assets/HeroeSablesAR/Scripts/HeroeSablesControlDemo.cs` | Control con teclado para la escena de prueba (no se usa en AR). |
| `Assets/HeroeSablesAR/Scripts/HeroeSablesCamaraSeguir.cs` | Cámara que sigue al héroe en la escena de prueba. |
| `Assets/HeroeSablesAR/Marcador/Marcador_HeroeSables.png` | Imagen de la tarjeta, que se agrega a `MarcadoresUNPA`. |
| `Imprimir/Marcador_HeroeSables.png` | La misma tarjeta, para imprimirla. |
| `Fuente/HeroeSables.blend` | Archivo editable de Blender 5.3 con el modelo y las animaciones. |
| `VistaPrevia/` | Portada y tira de animaciones del paquete original. |

## Instalación

1. Copia la carpeta **`Assets/HeroeSablesAR`** del ZIP dentro de la carpeta **`Assets`** de tu proyecto.
2. En Unity ve a **Tools → HeroeSables AR → 1 - Generar prefabs URP**. Se crea la carpeta `HeroeSablesAR/Generado` con 18 materiales, el controlador `HeroeSables_Ciclo` y dos prefabs:
   - `HeroeSables_AR.prefab`: mide **8 cm** (sin contar los sables) y se usa sobre la tarjeta.
   - `HeroeSables_Visual.prefab`: mide **1.85 m** y trae `CharacterController` y control de teclado, para escenas normales.
3. **Agrega el marcador a la biblioteca:**
   - Abre **`MarcadoresUNPA`** y pulsa **Add Image**.
   - Arrastra `HeroeSablesAR/Marcador/Marcador_HeroeSables.png` como textura.
   - En **Name** escribe exactamente **`HeroeSables`**.
   - Activa **Specify Size** y escribe el **ancho real de la tarjeta impresa en metros** (10 cm = `0.1`).
4. **En la escena `AR_Sol`:**
   - Selecciona **XR Origin → Add Component → Mostrar Heroe Sables**.
   - Arrastra `HeroeSables_AR.prefab` al campo **Prefab Heroe**.
   - Deja `MostrarSol`, `MostrarPersona` y `MostrarPersona2` como están.
5. Imprime `Imprimir/Marcador_HeroeSables.png` al tamaño que pusiste en el paso 3. Haz **Build And Run** y apunta a la tarjeta.

## Interacción en AR

| Acción | Qué hace |
| --- | --- |
| Tocar la pantalla | Ataca con el sable (`Atacar Al Tocar`) |
| Sin tocar nada | Cada 8 s ataca o salta solo (`Accion Automatica Cada`; `0` lo apaga) |
| Botones propios | `MostrarHeroeSables` tiene los métodos públicos `Atacar()`, `Saltar()`, `Morir()` y `Revivir()`. Conéctalos al **OnClick** de un botón de UI |

Cuando la tarjeta deja de verse y vuelve a aparecer, el héroe empieza otra vez en Idle.

## Prueba sin teléfono

Ve a **Tools → HeroeSables AR → 2 - Crear escena de prueba**, abre `HeroeSablesAR/Generado/Demo_HeroeSables.unity` y pulsa **Play**. Controles: WASD camina, Shift corre, Espacio salta, clic o J ataca, K muere y R revive. No agregues esa escena a la compilación de Android.

## Ajustes

- **Sale de espaldas:** en `MostrarHeroeSables`, cambia **Giro Y** de `180` a `0`.
- **Muy grande o muy chico:** cambia la escala de `HeroeSables_AR.prefab`. No cambies el ancho físico de la tarjeta para eso.
- **Flota o se hunde:** ajusta **Altura Sobre Tarjeta**. Los pies ya están en la base, así que normalmente va en `0`.
- **Colores:** cambia el color de cada material (`Heroe_Skin`, `Heroe_Pants`, etc.) en `Generado`. **Fuerza de la luz** controla el sombreado.
- **Sables de otro color:** cambia el color de `Heroe_Blade`.
- **Se ve rosa:** revisa que el proyecto use URP, que `ColorLuzHeroe.shader` esté en `HeroeSablesAR/Shaders` y que estés usando el prefab generado, no el FBX directo.
- **Se queda en pose T:** el Avatar Humanoid no se configuró. Selecciona el FBX → **Rig** → **Animation Type: Humanoid** → **Apply**, y vuelve a correr el paso 2.
- **No aparece:** revisa que el nombre en la biblioteca sea exactamente `HeroeSables`. Si es otro, cámbialo también en **Nombre Marcador**.

## Cambios respecto al paquete original

- Nueva estructura `Assets/HeroeSablesAR` + `Fuente` + `Imprimir` + `VistaPrevia`, igual que los paquetes de Persona.
- La configuración ya no corre sola al importar: se hace con el menú, como en los otros paquetes.
- Materiales con shader de luz incluida en lugar de URP Lit, porque la escena de AR no tiene luces. Ya no hacen falta las luces verdes ni el Bloom.
- Prefab pequeño para AR y script `MostrarHeroeSables` con interacción táctil.
- Clases renombradas (`HeroeSablesControlDemo`, `HeroeSablesCamaraSeguir`) y FBX renombrado a `HeroeSablesAR.fbx` para no chocar con el paquete original.
- El modelo y las animaciones no cambiaron.

## Notas

- Se verificó el FBX abriéndolo en Blender 5.3: tiene 22 huesos, 3 mallas y 6 animaciones, y los pies en Y = 0. No se abrió Unity ni se compiló un APK en el entorno de creación.
- `MostrarHeroeSables.cs` usa el evento `trackablesChanged` de AR Foundation 6, que es la versión que trae Unity 6.
- Para editar el modelo: abre `Fuente/HeroeSables.blend` y exporta a FBX con *Apply Scalings: FBX All*, *Forward: -Z*, *Up: Y*, *Add Leaf Bones: off*, *Bake Animation: NLA Strips*. Guárdalo como `HeroeSablesAR.fbx`.
