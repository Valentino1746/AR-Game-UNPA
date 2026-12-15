# Renderiza vistas de referencia del personaje.
# Uso: blender --background Persona2_Editable.blend --python renderizar_vistas.py -- <carpeta> [frame]
import bpy, sys, os, math
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SALIDA = args[0] if args else "//vistas"
FRAME = int(args[1]) if len(args) > 1 else 1
os.makedirs(SALIDA, exist_ok=True)
scene = bpy.context.scene
scene.frame_set(FRAME)

for motor in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
    try:
        scene.render.engine = motor
        break
    except TypeError:
        pass
scene.render.resolution_x, scene.render.resolution_y = 700, 900
scene.render.film_transparent = False
try:
    scene.view_settings.view_transform = "Standard"
except Exception:
    pass

mundo = bpy.data.worlds.new("Fondo")
mundo.use_nodes = True
bg = mundo.node_tree.nodes.get("Background")
bg.inputs[0].default_value = (0.40, 0.41, 0.43, 1)
bg.inputs[1].default_value = 1.0
scene.world = mundo

sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
sol.data.energy = 3.0
sol.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
scene.collection.objects.link(sol)

cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
scene.collection.objects.link(cam)
scene.camera = cam

def mirar(ob, objetivo):
    d = Vector(objetivo) - ob.location
    ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

vistas = {
    "frente":   ((0.0, -5.2, 1.0), (0, 0, 0.88), 24),
    "tres_cuartos": ((3.0, -4.2, 1.3), (0, 0, 0.88), 24),
    "lado":     ((5.2, 0.0, 1.0), (0, 0, 0.88), 24),
    "espalda":  ((0.0, 5.2, 1.0), (0, 0, 0.88), 24),
    "cara":     ((0.35, -1.2, 1.66), (0, 0, 1.635), 20),
    "cara_frente": ((0.0, -1.2, 1.64), (0, 0, 1.635), 20),
}
for nombre, (pos, obj, lente) in vistas.items():
    cam.location = pos
    mirar(cam, obj)
    cam.data.lens = 50 if nombre.startswith("cara") else 50
    cam.data.angle = math.radians(lente)
    if nombre.startswith("cara"):
        scene.render.resolution_x, scene.render.resolution_y = 700, 700
    else:
        scene.render.resolution_x, scene.render.resolution_y = 700, 900
    scene.render.filepath = os.path.join(SALIDA, f"{nombre}_f{FRAME}.png")
    bpy.ops.render.render(write_still=True)
print("VISTAS LISTAS")
