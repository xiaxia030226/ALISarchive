"""One shared panel tint sheet multiplies the security fleet's identification colours."""
import bpy
import numpy as np


class SecurityFinish:
    replace_color = False
    # Project the main armour of each machine into the same panel design.
    # Values are centre Y, half width, half length in the Blender rest pose.
    panels = {'Guard': ('Brow', -.06, .47, .48),
              'Marksman': ('Mantle', .137, .32, .583),
              'Mine': ('Float', 0, .408, .406),
              'Sentinel': ('Helmet', -.095, .81, .935)}

    def __init__(self, label):
        self.panel, self.y, self.width, self.depth = self.panels[label]

    def uv(self, name, material, p):
        if name != self.panel:
            return .05, .05
        return .5+.43*p.x/self.width, .5+.43*(p.y-self.y)/self.depth

    @staticmethod
    def save(path):
        j, i = np.mgrid[:512, :512] + .5
        x, y = abs(i-256)/220, (j-256)/220
        edge = x + np.maximum(abs(y)-.36, 0)*.45
        inset = np.maximum(x-.32, abs(y)-.52)
        seam = y+.58+.53*np.maximum(x-.38, 0)
        rgb = np.ones((512, 512, 4), dtype=np.float32)
        paint = rgb[:, :, :3]
        paint -= np.clip((edge-.45)*.36, 0, .19)[:, :, None] * [1, .9, .52]
        paint -= np.exp(-np.abs(inset)*13)[:, :, None] * [.26, .22, .13]
        paint[(abs(edge-.73)<.012) | ((abs(seam)<.012) & (edge<.73))] = (.57,.62,.75)
        paint[abs(edge-.69)<.015] = 1
        paint[(abs(seam-.052)<.018) & (x<.34)] = (.29,.38,.53)
        for dx in (.43, .52, .61):
            paint[(abs(x-dx-y*.32)<.024) & (abs(y)<.096)] = (.28,.37,.51)
        for dy in (.35, -.35):
            r = np.hypot(x-.56, y-dy)
            paint[r<.036] = (.42,.51,.64)
            paint[r<.018] = 1
        paint[:52, :52] = 1
        image = bpy.data.images.new(path.stem, 512, 512, alpha=False)
        image.colorspace_settings.name = 'Non-Color'
        image.pixels.foreach_set(rgb.ravel())
        image.filepath_raw = str(path)
        image.file_format = 'PNG'
        image.save()
