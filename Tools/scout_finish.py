"""CS-01 paint sheet. All projections are in the rest pose, in Blender metres."""
import bpy
import numpy as np
from mesh_kit import (shell, shade, red, crimson, ink, rubber, metal, bright,
                      glass, ruby, coral, hot, ice, gold)

# The lower right quadrant holds glass, rotor blades, lens and small-part swatches.
PALETTE = [shell, shade, red, crimson, ink, rubber, metal, bright,
           glass, ruby, coral, hot, ice, gold]
SIZE = 1024


def mix(pixels, rgb, weight):
    pixels += (np.array(rgb) - pixels) * np.clip(weight, 0, 1)[..., None]


def line(distance, width):
    return np.clip((width - np.abs(distance)) * 600 + .5, 0, 1)


class ScoutFinish:
    replace_color = True

    def __init__(self, path):
        sheet = np.ones((SIZE, SIZE, 3), dtype=np.float32) * 215
        j, i = np.mgrid[:512, :512] + .5
        hood = sheet[512:, :512]
        x, y = abs(i - 256) / 540, (j - 246) / 540
        hood[:] = (251, 252, 255)
        # Cool shoulder planes, raised lip and two inset service panels.
        edge = x + .45 * np.maximum(abs(y) - .145, 0)
        mix(hood, (148, 170, 213), (edge - .16) * 3.3)
        seam = edge - .238
        mix(hood, (107, 136, 182), line(seam, .0035))
        mix(hood, (255, 255, 255), line(seam + .009, .005))
        cut = y + .228 + np.maximum(0, x - .15) * .55
        mix(hood, (126, 151, 184), line(cut, .003) * (edge < .238))
        intake = np.maximum(x - .095, abs(y - .055) - .118)
        mix(hood, (78, 97, 144), .6 * np.exp(-np.maximum(intake, 0) * 42))
        for px, py in [(.208, -.196), (.135, .155)]:
            r = np.hypot(x - px, y - py)
            mix(hood, (66, 85, 128), line(r, .009))
            mix(hood, (207, 226, 255), line(r, .004))
        # Yellow release tabs.
        mix(hood, (52, 74, 112), (abs(x - .178) < .041) & (abs(y - .047) < .018))
        mix(hood, (255, 184, 60), (abs(x - .178) < .033) & (abs(y - .047) < .012))

        # White and vermilion cowls use separate islands to avoid mip bleeding.
        x, y = (i - 256) / 610, (j - 256) / 610
        r = np.hypot(x, y)
        a = np.arctan2(y, x)
        for ring, base, shadow, glint in [
                (sheet[512:, 512:], (244, 249, 255), (116, 139, 186), (255, 255, 255)),
                (sheet[:512, :512], (246, 57, 85), (157, 27, 74), (255, 165, 151))]:
            ring[:] = base
            mix(ring, shadow, .27 + .18*np.sin(a*2) + .35*(r < .282))
            mix(ring, shadow, line(r - .284, .0035))
            mix(ring, glint, line(r - .35, .005) * .88)
            mix(ring, glint, line(r - .294, .0025) * .62)
            for angle in [-1.47, .19, 1.62, 2.78]:
                stripe = a - angle + .95*(r - .32)
                mix(ring, shadow, line(stripe, .012))
                mix(ring, glint, line(stripe - .028, .008))

        # Fit the rescue decal into the unused centre of the white ring.
        stripe = sheet[644:892, 728:808]
        x, y = abs(i[:248, :80]-40)/340, (j[:248, :80]-124)/300
        stripe[:] = (244, 51, 81)
        mix(stripe, (181, 24, 61), (x-.028)*15)
        for offset in [.285, .324]:
            mix(stripe, (255, 237, 222), line(y + offset - .46*x, .009) * (x < .039))

        visor = sheet[288:512, 512:]
        x, z = (i[:224] - 256) / 650, (j[:224] - 112) / 570
        visor[:] = (21, 30, 56)
        mix(visor, (68, 90, 140), .8 * (z + .1) / .24)
        mix(visor, (119, 168, 213), .65 * line(z + .29*x*x - .079, .008))
        mix(visor, (137, 196, 232), .31 * line(abs(x-.43*z) - .206, .019))
        lens = sheet[:288, 512:768]
        x, z = (i[:288, :256] - 128) / 1350, (j[:288, :256] - 144) / 1350
        lens[:] = (147, 12, 59)
        mix(lens, (255, 89, 65), np.hypot(x, z) * 9 - z * 6)
        mix(lens, (255, 206, 164), .93 * line(np.hypot(x, z) - .062, .003))
        blade = sheet[224:288, 768:]
        radius = i[:64, :256] / 1000
        blade[:] = (60, 80, 123)
        mix(blade, (153, 190, 220), (radius - .061) * 6)
        mix(blade, (58, 78, 111), line(radius - .18, .009))
        for k, mat in enumerate(PALETTE):
            row, col = divmod(k, 8)
            rgb = np.asarray(mat.diffuse_color[:3])
            sheet[112*row:112*row+112, 768+32*col:800+32*col] = 255*np.where(
                rgb < .0031308, 12.92*rgb, 1.055*rgb**(1/2.4)-.055)
        image = bpy.data.images.new(path.stem, SIZE, SIZE, alpha=False)
        image.colorspace_settings.name = 'Non-Color'
        rgba = np.ones((SIZE, SIZE, 4), dtype=np.float32)
        rgba[:, :, :3] = sheet / 255
        image.pixels.foreach_set(rgba.ravel())
        image.filepath_raw = str(path)
        image.file_format = 'PNG'
        image.save()

    @staticmethod
    def uv(name, mat, p):
        x, y, z = p
        if name == 'Ceramic hood':
            u, v = 256+540*x, 758+540*y
        elif name == 'Rescue stripe':
            u, v = 768+340*x, 768+300*y
        elif name == 'Segmented cowl':
            u = (768 if mat == shell else 256) + 610*(abs(x)-.672)
            v = (768 if mat == shell else 256) + 610*(y-.067)
        elif name == 'Wraparound visor':
            u, v = 768+650*x, 400+570*(z-.032)
        elif name == 'Ruby lens':
            u, v = 640+1350*x, 144+1350*(z-.032)
        elif name == 'Scimitar blade' and mat == metal:
            u, v = 768+1000*np.hypot(abs(x)-.672, y-.067), 256
        else:
            row, col = divmod(PALETTE.index(mat), 8)
            u, v = 784+32*col, 56+112*row
        return u/SIZE, v/SIZE
