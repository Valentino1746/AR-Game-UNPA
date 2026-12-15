# Crea el personaje low-poly "Persona2" en Blender 5.x
# Uso: blender --background --python crear_persona2.py -- <carpeta_salida>
# Ejes de Blender: Z arriba, el personaje mira hacia -Y. Unidades en metros.

import bpy, bmesh, math, random, sys, os
from mathutils import Vector, Matrix, Euler

random.seed(11)
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SALIDA = args[0] if args else os.path.join(os.path.dirname(__file__), "salida")
os.makedirs(SALIDA, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---------------------------------------------------------------- materiales
# Colores en sRGB (los mismos se usan en el instalador de Unity)
COLORES = {
    "MAT_Piel":      (0.80, 0.61, 0.50),
    "MAT_Playera":   (0.33, 0.36, 0.46),
    "MAT_Pantalon":  (0.10, 0.10, 0.11),
    "MAT_Cordon":    (0.30, 0.30, 0.32),
    "MAT_Crocs":     (0.13, 0.13, 0.14),
    "MAT_Suela":     (0.47, 0.43, 0.39),
    "MAT_Cabello":   (0.05, 0.045, 0.045),
    "MAT_Lentes":    (0.03, 0.03, 0.035),
    "MAT_Ojos":      (0.14, 0.09, 0.06),
    "MAT_Blanco":    (0.93, 0.91, 0.88),
    "MAT_Labios":    (0.72, 0.49, 0.43),
    "MAT_Amarillo":  (0.90, 0.83, 0.18),
    "MAT_Turquesa":  (0.22, 0.72, 0.68),
    "MAT_Rosa":      (0.88, 0.42, 0.62),
}

def s2l(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

MATERIALES = {}
for nombre, rgb in COLORES.items():
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    lin = tuple(s2l(c) for c in rgb) + (1.0,)
    bsdf.inputs["Base Color"].default_value = lin
    bsdf.inputs["Roughness"].default_value = 0.85
    m.diffuse_color = lin
    MATERIALES[nombre] = m

# ---------------------------------------------------------------- constructor de piezas
class Pieza:
    """Acumula geometría en un bmesh con índices de material por cara."""
    def __init__(self, nombre, pivote=(0, 0, 0)):
        self.nombre = nombre
        self.pivote = Vector(pivote)
        self.bm = bmesh.new()
        self.mats = []

    def idx(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def _marcar(self, verts, mat):
        i = self.idx(mat)
        caras = {f for v in verts for f in v.link_faces}
        for f in caras:
            f.material_index = i
        return caras

    def loft(self, anillos, mat, tapa_abajo=True, tapa_arriba=True):
        """anillos: lista de listas de puntos (mismo número de puntos)."""
        bm = self.bm
        filas = [[bm.verts.new(p) for p in anillo] for anillo in anillos]
        n = len(anillos[0])
        caras = []
        for a, b in zip(filas[:-1], filas[1:]):
            for i in range(n):
                j = (i + 1) % n
                caras.append(bm.faces.new((a[i], a[j], b[j], b[i])))
        if tapa_abajo:
            caras.append(bm.faces.new(list(reversed(filas[0]))))
        if tapa_arriba:
            caras.append(bm.faces.new(filas[-1]))
        i = self.idx(mat)
        for f in caras:
            f.material_index = i
        return filas

    def caja(self, centro, tam, mat, rot=(0, 0, 0)):
        m = (Matrix.Translation(centro) @ Euler(rot).to_matrix().to_4x4()
             @ Matrix.Diagonal((tam[0], tam[1], tam[2], 1)))
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)
        return self._marcar(r["verts"], mat)

    def bola(self, centro, radios, mat, sub=1, rot=(0, 0, 0)):
        m = (Matrix.Translation(centro) @ Euler(rot).to_matrix().to_4x4()
             @ Matrix.Diagonal((radios[0], radios[1], radios[2], 1)))
        r = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=1.0, matrix=m)
        return self._marcar(r["verts"], mat)

    def tubo(self, p1, p2, r1, r2, mat, lados=8, giro=0.0):
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        m = (Matrix.Translation((p1 + p2) / 2) @ q.to_matrix().to_4x4()
             @ Matrix.Rotation(giro, 4, "Z"))
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=lados,
                                  radius1=r1, radius2=r2, depth=d.length, matrix=m)
        return self._marcar(r["verts"], mat)

    def crear(self, padre=None):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.translate(bm, verts=bm.verts, vec=-self.pivote)
        me = bpy.data.meshes.new(self.nombre + "_Mesh")
        bm.to_mesh(me)
        bm.free()
        for p in me.polygons:
            p.use_smooth = False
        for mat in self.mats:
            me.materials.append(MATERIALES[mat])
        ob = bpy.data.objects.new(self.nombre, me)
        scene.collection.objects.link(ob)
        if padre is not None:
            ob.parent = padre
            ob.location = self.pivote - Vector(padre["pivote_mundo"])
        else:
            ob.location = self.pivote
        ob["pivote_mundo"] = self.pivote.copy()
        return ob


def elipse(cx, cy, z, rx, ry_frente, ry_atras=None, n=12, fase=0.0):
    """Anillo horizontal. El frente es -Y."""
    if ry_atras is None:
        ry_atras = ry_frente
    pts = []
    for k in range(n):
        a = fase + 2 * math.pi * k / n
        s = math.sin(a)
        ry = ry_frente if s < 0 else ry_atras
        pts.append(Vector((cx + rx * math.cos(a), cy + ry * s, z)))
    return pts

# ================================================================ PIERNAS (cadera, piernas, pies)
pie = Pieza("Piernas")

# Cadera y cintura del pants
pie.loft([
    elipse(0, 0.005, 0.80, 0.164, 0.095, 0.105, n=14),
    elipse(0, 0.005, 0.88, 0.164, 0.098, 0.110, n=14),
    elipse(0, 0.0,   0.96, 0.152, 0.098, 0.100, n=14),
    elipse(0, 0.0,   1.00, 0.146, 0.094, 0.096, n=14),
], "MAT_Pantalon")
# Cordón del pants (se asoma bajo la playera)
for lado in (-1, 1):
    pie.tubo((lado * 0.012, -0.100, 0.935), (lado * 0.020, -0.104, 0.865), 0.0035, 0.0035, "MAT_Cordon", lados=4)
    pie.bola((lado * 0.020, -0.104, 0.862), (0.006, 0.005, 0.008), "MAT_Cordon", sub=1)

for lado in (-1, 1):
    x = lado * 0.088
    # Pierna de jogger: se adelgaza hasta el puño
    pie.loft([
        elipse(x, 0.005, 0.83, 0.072, 0.078, 0.082, n=10),
        elipse(x + lado * 0.002, 0.005, 0.70, 0.066, 0.070, 0.072, n=10),
        elipse(x, -0.002, 0.52, 0.056, 0.058, 0.058, n=10),
        elipse(x, 0.004, 0.46, 0.054, 0.056, 0.060, n=10),
        elipse(x, 0.010, 0.32, 0.050, 0.050, 0.056, n=10),
        elipse(x, 0.012, 0.19, 0.043, 0.043, 0.046, n=10),
    ], "MAT_Pantalon")
    # Puño elástico del jogger
    pie.loft([
        elipse(x, 0.012, 0.105, 0.045, 0.045, 0.047, n=10),
        elipse(x, 0.012, 0.125, 0.047, 0.047, 0.049, n=10),
        elipse(x, 0.012, 0.175, 0.047, 0.047, 0.049, n=10),
        elipse(x, 0.012, 0.195, 0.044, 0.044, 0.046, n=10),
    ], "MAT_Pantalon")
    # Tobillo
    pie.tubo((x, 0.018, 0.05), (x, 0.014, 0.115), 0.033, 0.035, "MAT_Piel", lados=8)

    # Crocs: suela
    pie.loft([
        elipse(x, -0.035, 0.000, 0.050, 0.145, 0.120, n=12),
        elipse(x, -0.035, 0.022, 0.052, 0.147, 0.122, n=12),
    ], "MAT_Suela")
    # Crocs: parte de arriba, cubre los dedos y el empeine
    pie.loft([
        elipse(x, -0.035, 0.022, 0.050, 0.142, 0.118, n=12),
        elipse(x, -0.040, 0.055, 0.049, 0.136, 0.110, n=12),
        elipse(x, -0.060, 0.085, 0.043, 0.105, 0.060, n=12),
        elipse(x, -0.085, 0.098, 0.030, 0.070, 0.030, n=12),
    ], "MAT_Crocs")
    # Hoyitos de ventilación (puntos grises en el empeine)
    for hx, hy, hz in ((-0.020, -0.125, 0.083), (0.0, -0.135, 0.084), (0.020, -0.125, 0.083),
                       (-0.012, -0.100, 0.094), (0.012, -0.100, 0.094)):
        pie.bola((x + hx, hy - 0.035 + 0.035, hz), (0.0065, 0.0065, 0.003), "MAT_Suela", sub=1)
    # Correa del talón y botón lateral
    for s in (-1, 1):
        pie.caja((x + s * 0.050, 0.030, 0.050), (0.008, 0.075, 0.016), "MAT_Crocs")
        pie.bola((x + s * 0.054, -0.015, 0.072), (0.004, 0.012, 0.012), "MAT_Suela", sub=1)
    pie.caja((x, 0.066, 0.050), (0.100, 0.010, 0.016), "MAT_Crocs")

piernas = pie.crear()

# ================================================================ TORSO
torso = Pieza("Torso", pivote=(0, 0, 0.95))
anillos_torso = [
    (0.920, 0.160, 0.110, 0.112, 0.000),
    (0.950, 0.162, 0.112, 0.114, 0.000),
    (1.050, 0.156, 0.106, 0.106, 0.000),
    (1.170, 0.162, 0.110, 0.110, -0.004),
    (1.290, 0.172, 0.112, 0.108, -0.006),
    (1.380, 0.180, 0.098, 0.096, -0.002),
    (1.430, 0.160, 0.082, 0.082, 0.004),
    (1.460, 0.105, 0.068, 0.070, 0.006),
    (1.475, 0.062, 0.052, 0.054, 0.006),
]
torso.loft([elipse(0, cy, z, rx, ryf, rya, n=16) for z, rx, ryf, rya, cy in anillos_torso], "MAT_Playera")
# Cuello de la playera (borde redondo)
torso.loft([
    elipse(0, 0.006, 1.462, 0.066, 0.058, 0.058, n=12),
    elipse(0, 0.006, 1.482, 0.064, 0.056, 0.056, n=12),
], "MAT_Playera")
# Cuello (piel)
torso.tubo((0, 0.008, 1.44), (0, 0.010, 1.56), 0.048, 0.045, "MAT_Piel", lados=10)

# Estampado abstracto al frente (colores parecidos, sin personajes)
def y_pecho(x, z):
    # Superficie frontal aproximada del pecho (interpolada de los anillos)
    zs = [a[0] for a in anillos_torso]
    for (z0, rx0, ry0, _, c0), (z1, rx1, ry1, _, c1) in zip(anillos_torso[:-1], anillos_torso[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            rx = rx0 + (rx1 - rx0) * t
            ry = ry0 + (ry1 - ry0) * t
            cy = c0 + (c1 - c0) * t
            return cy - ry * math.sqrt(max(0.0, 1 - (x / rx) ** 2))
    return -0.11

def placa(x, z, w, h, mat, inclin=0.0):
    y = y_pecho(x, z) - 0.0035
    pend = (y_pecho(x + 0.005, z) - y_pecho(x - 0.005, z)) / 0.01
    torso.caja((x, y, z), (w, 0.004, h), mat, rot=(0, inclin, -math.atan(pend)))

# Texto amarillo de dos renglones, pegado a la curva del pecho
def texto_en_pecho(texto, tam, z_base, mat):
    cu = bpy.data.curves.new("txt", "FONT")
    cu.body = texto
    cu.size = tam
    cu.align_x = "CENTER"
    cu.extrude = 0.0012
    cu.resolution_u = 2
    ob = bpy.data.objects.new("txt", cu)
    scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    me = ev.to_mesh()
    tmp = bmesh.new()
    tmp.from_mesh(me)
    for v in tmp.verts:
        x, z, d = v.co.x, v.co.y + z_base, v.co.z
        v.co = (x, y_pecho(x, z) - 0.0025 - d, z)
    me2 = bpy.data.meshes.new("txt2")
    tmp.to_mesh(me2)
    tmp.free()
    ev.to_mesh_clear()
    bpy.data.objects.remove(ob)
    antes = set(torso.bm.faces)
    torso.bm.from_mesh(me2)
    i = torso.idx(mat)
    for f in torso.bm.faces:
        if f not in antes:
            f.material_index = i
    bpy.data.meshes.remove(me2)

texto_en_pecho("KEEP", 0.040, 1.205, "MAT_Amarillo")
texto_en_pecho("RUNNING", 0.036, 1.165, "MAT_Amarillo")
# Figura circular turquesa arriba
for k in range(8):
    a = 2 * math.pi * k / 8
    placa(-0.010 + 0.035 * math.cos(a), 1.285 + 0.030 * math.sin(a), 0.020, 0.012, "MAT_Turquesa", inclin=a)
placa(-0.010, 1.285, 0.030, 0.030, "MAT_Playera")
# Rayos en zigzag
for i, (xx, zz) in enumerate(((0.040, 1.300), (0.055, 1.285), (0.070, 1.300), (0.085, 1.288))):
    placa(xx, zz, 0.018, 0.006, "MAT_Turquesa" if i % 2 else "MAT_Amarillo", inclin=0.6 * (-1) ** i)
# Cuadros tipo bandera (amarillo y negro)
for (cx, cz) in ((-0.090, 1.250), (0.085, 1.110)):
    for i in range(3):
        for j in range(3):
            placa(cx + i * 0.011, cz + j * 0.011, 0.010, 0.010,
                  "MAT_Amarillo" if (i + j) % 2 == 0 else "MAT_Pantalon")
# Detalles rosas y amarillos abajo
placa(-0.045, 1.110, 0.035, 0.008, "MAT_Rosa", inclin=0.2)
placa(0.010, 1.100, 0.050, 0.007, "MAT_Turquesa", inclin=-0.1)
placa(0.035, 1.125, 0.012, 0.012, "MAT_Rosa")
placa(-0.080, 1.300, 0.012, 0.020, "MAT_Amarillo", inclin=0.3)

torso_ob = torso.crear()

# ================================================================ BRAZOS
brazos = {}
for lado, sufijo in ((1, "I"), (-1, "D")):  # +X es el lado izquierdo del personaje (mira a -Y)
    hombro = Vector((lado * 0.165, 0.004, 1.395))
    codo = Vector((lado * 0.222, 0.018, 1.125))
    muneca = Vector((lado * 0.240, -0.010, 0.880))

    b = Pieza("Brazo_" + sufijo, pivote=hombro)
    # Manga corta
    manga_fin = hombro + (codo - hombro) * 0.42
    b.tubo(hombro + Vector((lado * -0.020, 0, -0.008)), manga_fin, 0.054, 0.052, "MAT_Playera", lados=10)
    b.tubo(manga_fin + (manga_fin - hombro).normalized() * -0.004,
           manga_fin + (manga_fin - hombro).normalized() * 0.008, 0.055, 0.055, "MAT_Playera", lados=10)
    # Brazo (piel) dentro de la manga hasta el codo
    b.tubo(hombro + (codo - hombro) * 0.25, codo, 0.040, 0.031, "MAT_Piel", lados=8)
    b.bola(codo, (0.031, 0.031, 0.031), "MAT_Piel", sub=1)
    brazo_ob = b.crear(padre=torso_ob)

    a = Pieza("Antebrazo_" + sufijo, pivote=codo)
    a.tubo(codo, muneca, 0.031, 0.022, "MAT_Piel", lados=8)
    # Mano: palma, dedos juntos y pulgar
    palma = muneca + Vector((lado * 0.004, -0.004, -0.045))
    a.bola(palma, (0.018, 0.035, 0.045), "MAT_Piel", sub=1, rot=(0.1, lado * 0.12, 0))
    a.bola(palma + Vector((lado * 0.002, -0.004, -0.045)), (0.015, 0.030, 0.030), "MAT_Piel", sub=1,
           rot=(0.25, 0, 0))
    a.tubo(muneca + Vector((-lado * 0.004, -0.024, -0.018)),
           muneca + Vector((-lado * 0.010, -0.040, -0.058)), 0.010, 0.008, "MAT_Piel", lados=6)
    brazos[sufijo] = (brazo_ob, a.crear(padre=brazo_ob))

# ================================================================ CABEZA
CENTRO_Y = 0.004
cab = Pieza("Cabeza", pivote=(0, 0.010, 1.515))

# (z, rx, ry_frente, ry_atras, desplazamiento_y)
anillos_cabeza = [
    (1.505, 0.034, 0.030, 0.024, -0.036),
    (1.520, 0.054, 0.050, 0.044, -0.020),
    (1.545, 0.068, 0.068, 0.068, -0.012),
    (1.575, 0.077, 0.082, 0.084, -0.004),
    (1.605, 0.082, 0.088, 0.094, 0.000),
    (1.640, 0.084, 0.088, 0.100, 0.002),
    (1.675, 0.083, 0.084, 0.102, 0.004),
    (1.705, 0.076, 0.074, 0.096, 0.006),
    (1.730, 0.062, 0.058, 0.080, 0.008),
    (1.750, 0.038, 0.034, 0.050, 0.010),
]
cab.loft([elipse(0, CENTRO_Y + cy, z, rx, ryf, rya, n=14, fase=-math.pi / 2)
          for z, rx, ryf, rya, cy in anillos_cabeza], "MAT_Piel")

def frente_y(x, z):
    for (z0, rx0, ry0, _, c0), (z1, rx1, ry1, _, c1) in zip(anillos_cabeza[:-1], anillos_cabeza[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            rx = rx0 + (rx1 - rx0) * t
            ry = ry0 + (ry1 - ry0) * t
            cy = c0 + (c1 - c0) * t
            return CENTRO_Y + cy - ry * math.sqrt(max(0.0, 1 - (x / rx) ** 2))
    return -0.08

# Nariz: puente angosto, punta y aletas
bm = cab.bm
yf = frente_y(0, 1.640)
pts = [
    (-0.007, yf - 0.001, 1.645), (0.007, yf - 0.001, 1.645),       # 0,1 puente
    (-0.010, -0.106, 1.603), (0.010, -0.106, 1.603),               # 2,3 dorso bajo
    (0.000, -0.114, 1.594),                                         # 4 punta
    (-0.019, frente_y(-0.019, 1.588) - 0.004, 1.586),              # 5 aleta izq
    (0.019, frente_y(0.019, 1.588) - 0.004, 1.586),                # 6 aleta der
    (0.000, -0.099, 1.581),                                         # 7 base
    (-0.016, frente_y(-0.016, 1.612) + 0.006, 1.612),              # 8 mejilla izq (dentro)
    (0.016, frente_y(0.016, 1.612) + 0.006, 1.612),                # 9 mejilla der (dentro)
]
v = [bm.verts.new(p) for p in pts]
iN = cab.idx("MAT_Piel")
for cara in ((0, 1, 3, 2), (2, 3, 4), (0, 2, 5, 8), (1, 9, 6, 3), (2, 4, 5), (3, 6, 4),
             (4, 7, 5), (4, 6, 7), (5, 7, 6, 9, 8), (0, 8, 9, 1)):
    bm.faces.new([v[i] for i in cara]).material_index = iN

# Ojos: blanco + iris
for s in (-1, 1):
    x = s * 0.034
    y = frente_y(x, 1.635)
    cab.bola((x, y + 0.002, 1.635), (0.015, 0.006, 0.008), "MAT_Blanco", sub=1)
    cab.bola((x, y - 0.002, 1.635), (0.0075, 0.004, 0.0075), "MAT_Ojos", sub=1)
    # Párpado superior y ceja (pobladas, como en la foto)
    cab.caja((x, y - 0.001, 1.6435), (0.030, 0.006, 0.004), "MAT_Piel")
    cab.caja((x, frente_y(x, 1.660) - 0.003, 1.662), (0.036, 0.008, 0.008), "MAT_Cabello",
             rot=(0, -s * 0.10, 0))

# Boca y labios
cab.caja((0, frente_y(0, 1.560) + 0.001, 1.561), (0.030, 0.006, 0.0045), "MAT_Labios")
cab.caja((0, frente_y(0, 1.553) + 0.001, 1.5535), (0.024, 0.007, 0.0055), "MAT_Labios")

# Orejas
for s in (-1, 1):
    cab.bola((s * 0.083, 0.012, 1.625), (0.012, 0.022, 0.032), "MAT_Piel", sub=1, rot=(0, s * 0.25, 0))
    cab.bola((s * 0.088, 0.014, 1.626), (0.006, 0.013, 0.020), "MAT_Piel", sub=1)

# Lentes: armazón negro rectangular
LZ = 1.634
for s in (-1, 1):
    cx = s * 0.037
    cy = frente_y(cx, LZ) - 0.016
    w, h, g = 0.054, 0.036, 0.0065
    cab.caja((cx, cy, LZ + h / 2 - g / 2), (w, 0.007, g * 1.2), "MAT_Lentes")
    cab.caja((cx, cy, LZ - h / 2 + g / 2), (w, 0.007, g), "MAT_Lentes")
    cab.caja((cx - w / 2 + g / 2, cy, LZ), (g, 0.007, h), "MAT_Lentes")
    cab.caja((cx + w / 2 - g / 2, cy, LZ), (g, 0.007, h), "MAT_Lentes")
    # Patas hacia las orejas
    cab.tubo((s * 0.064, cy + 0.003, LZ + 0.012), (s * 0.090, 0.012, LZ + 0.004), 0.003, 0.003,
             "MAT_Lentes", lados=4)
# Puente
cab.caja((0, frente_y(0, LZ) - 0.017, LZ + 0.006), (0.022, 0.006, 0.006), "MAT_Lentes")

# Patillas
for s in (-1, 1):
    cab.caja((s * 0.081, 0.000, 1.615), (0.010, 0.020, 0.050), "MAT_Cabello")

# Cabello rizado: base oscura + rizos (icosaedros)
cab.bola((0, 0.016, 1.700), (0.088, 0.102, 0.066), "MAT_Cabello", sub=2)
cab.bola((0, 0.040, 1.660), (0.082, 0.072, 0.060), "MAT_Cabello", sub=2)

centro_pelo = Vector((0, 0.014, 1.662))
radios_pelo = Vector((0.094, 0.108, 0.098))
rizos = 0
for i in range(18):                      # polar desde arriba
    t = 0.05 + i * 0.13
    for k in range(int(4 + 14 * math.sin(min(t, math.pi / 2)))):
        phi = 2 * math.pi * (k + random.random() * 0.5) / int(4 + 14 * math.sin(min(t, math.pi / 2)))
        d = Vector((math.sin(t) * math.cos(phi), math.sin(t) * math.sin(phi), math.cos(t)))
        p = centro_pelo + Vector((d.x * radios_pelo.x, d.y * radios_pelo.y, d.z * radios_pelo.z))
        frente = max(-d.y, 0)
        atras = max(d.y, 0)
        linea = 1.652 + 0.050 * frente ** 0.8 - 0.075 * atras
        if p.z < linea:
            continue
        # Despejar las orejas
        if abs(d.x) > 0.75 and p.z < 1.66 and d.y < 0.35:
            continue
        r = random.uniform(0.020, 0.030)
        cab.bola(p + d * 0.004, (r, r, r * 0.9), "MAT_Cabello", sub=0,
                 rot=(random.uniform(0, 3), random.uniform(0, 3), random.uniform(0, 3)))
        rizos += 1
# Base del cabello en la nuca
cab.bola((0, 0.034, 1.630), (0.080, 0.072, 0.075), "MAT_Cabello", sub=2)

cabeza_ob = cab.crear(padre=torso_ob)

# ================================================================ ANIMACIÓN (6 s en bucle)
scene.render.fps = 24
scene.frame_start, scene.frame_end = 1, 145
DUR = 144

def onda(f, ciclos=1, fase=0.0):
    return math.sin(2 * math.pi * (ciclos * (f - 1) / DUR + fase))

def clave(ob, ruta, valor_fn, paso=6):
    for f in range(1, DUR + 2, paso):
        setattr_val = valor_fn(f)
        base = list(getattr(ob, ruta))
        for i, v in enumerate(setattr_val):
            if v is not None:
                base[i] = v
        setattr(ob, ruta, base)
        ob.keyframe_insert(ruta, frame=f)

loc_t = torso_ob.location.copy()
clave(torso_ob, "location", lambda f: (loc_t.x + 0.004 * onda(f), loc_t.y, loc_t.z + 0.0035 * onda(f, 2)))
clave(torso_ob, "rotation_euler", lambda f: (math.radians(1.0 * onda(f, 2, 0.25)),
                                             math.radians(1.6 * onda(f)), math.radians(2.0 * onda(f, 1, 0.1))))
clave(piernas, "location", lambda f: (0.002 * onda(f), 0, 0))

# Cabeza: mira a un lado, regresa, mira al otro
def giro_cabeza(f):
    t = (f - 1) / DUR * 6.0
    puntos = [(0, 0), (1.0, 0), (1.6, 28), (2.6, 28), (3.3, -4), (3.9, -22), (4.9, -22), (5.6, 0), (6, 0)]
    for (t0, a0), (t1, a1) in zip(puntos[:-1], puntos[1:]):
        if t0 <= t <= t1:
            u = (t - t0) / (t1 - t0) if t1 > t0 else 0
            u = u * u * (3 - 2 * u)
            return a0 + (a1 - a0) * u
    return 0
clave(cabeza_ob, "rotation_euler", lambda f: (math.radians(-2.5 * onda(f, 2, 0.1)),
                                              math.radians(1.5 * onda(f, 1, 0.3)),
                                              math.radians(giro_cabeza(f))), paso=3)

for sufijo, s in (("I", 1), ("D", -1)):
    brazo, ante = brazos[sufijo]
    clave(brazo, "rotation_euler", lambda f, s=s: (math.radians(3.0 * onda(f, 1, 0.25 if s > 0 else 0.75)),
                                                  math.radians(s * (2.0 + 1.0 * onda(f, 2))), None))
    clave(ante, "rotation_euler", lambda f, s=s: (math.radians(-6 - 3 * onda(f, 1, 0.5 if s > 0 else 0.0)),
                                                 None, None))

# Que el bucle no tenga saltos: tangentes automáticas y ciclo
for ob in bpy.data.objects:
    ad = ob.animation_data
    if ad and ad.action:
        ad.action.name = "Persona2_Idle"
        try:
            curvas = ad.action.fcurves
        except AttributeError:   # Acciones por capas (Blender 4.4+)
            curvas = [c for l in ad.action.layers for s in l.strips
                      for bag in s.channelbags for c in bag.fcurves]
        for fc in curvas:
            fc.modifiers.new("CYCLES")
            for kp in fc.keyframe_points:
                kp.interpolation = "BEZIER"
                kp.handle_left_type = kp.handle_right_type = "AUTO_CLAMPED"

scene.frame_set(1)

# Quitar propiedades auxiliares
for ob in bpy.data.objects:
    if "pivote_mundo" in ob:
        del ob["pivote_mundo"]

# ================================================================ info, guardado y exportación
tris = 0
dg = bpy.context.evaluated_depsgraph_get()
for ob in bpy.data.objects:
    if ob.type == "MESH":
        tris += sum(len(p.vertices) - 2 for p in ob.data.polygons)
print("TRIANGULOS", tris, "RIZOS", rizos)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SALIDA, "Persona2_Editable.blend"))

bpy.ops.export_scene.fbx(
    filepath=os.path.join(SALIDA, "Persona2_LowPoly.fbx"),
    use_selection=False,
    object_types={"MESH", "EMPTY"},
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z", axis_up="Y",
    mesh_smooth_type="FACE",
    use_mesh_modifiers=True,
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_bones=False,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
)
print("LISTO", SALIDA)
