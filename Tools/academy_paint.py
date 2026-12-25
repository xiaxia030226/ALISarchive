"""Per-part projection of the AcademyPaint 4 x 4 sheet onto UV1.
UV0 retains each machine's original livery. Unpainted faces use (0, 0).
"""
from math import atan2, degrees, hypot
from mathutils import Vector

# Surface names come from the Blender source primitives, before mesh joining.
# XY is the top plane, XZ faces the camera. A mirrored wing shares its mate's art.
MACHINES = {
    'CoreDrops': {},  # Small painted facets and raised insignia use the vertex palette.
    'Specialists': {
        'Aegis': (11, 'xz'), 'Visor cap': (11, 'xy'), 'Triage': (10, 'xy'),
        'Recoil guard': (4, 'xy'), 'Tread guard': (0, 'xy'),
        'Spectre': (5, 'xy'), 'Cloak emitter': (1, 'xy'),
        'Anchorage': (1, 'xy'), 'Condenser': (5, 'xy'),
        'Launch bay': (10, 'xy'), 'Bridge': (11, 'xy'),
        'Pauldron': (7, 'xy'), 'Rank': (6, 'xy'), 'Beacon wing': (11, 'xy'),
    },
    'CS01': {
        'Rudder': (6, 'yz'), 'Cheek armour': (10, 'yz'),
        'Chin bumper': (6, 'xz'), 'Pressure hull': (7, 'xz'),
        'Gun cradle': (7, 'xy'), 'Pylon cap': (10, 'xy'),
        'Stator': (7, 'xz'), 'Rudder root': (7, 'xy'),
    },
    'Guard': {
        'Brow': (0, 'xy'), 'Reactive armour': (4, 'xy'),
        'End cap': (10, 'xy'), 'Cradle': (7, 'yz'), 'Chin': (10, 'xz'),
    },
    'Marksman': {
        'Mantle': (1, 'xy'), 'Fin': (5, 'xy'), 'Stabiliser': (5, 'yz'),
        'Stock': (7, 'xy'), 'Tip': (5, 'xy'), 'Dart': (7, 'xz'),
    },
    'Mine': {
        'Float': (2, 'xy'), 'Boot': (6, 'xz'), 'Claw': (7, 'yz'),
    },
    'Sentinel': {
        'Helmet': (3, 'xy'), 'Mantle': (10, 'xy'), 'Slab': (6, 'xy'),
        'Spine': (6, 'xy'), 'Vane': (3, 'xy'), 'Breech': (7, 'yz'),
        'Keel': (7, 'xz'), 'Mask': (7, 'xz'),
    }
}


def campus(part, name, color, span):
    w, d, h = span
    if part in ('Cherry', 'Garden'):
        if name in ('Blossoms', 'Bud', 'Bush'):
            return (12 if part == 'Cherry' and name != 'Bush' else 13, 'canopy')
        if w > 2 and h > .3: return (10, 'xz')
    if part == 'Spring' and name == 'Tier' and color == 'Pool': return (14, 'xy')
    if part == 'Gate':
        if w > 1.9 and color in ('Cerulean', 'Pool'): return (9, 'gate')
        if color in ('Glacier | porcelain', 'Glacier | underside'): return (10, 'xz')
    if part == 'Tower' and w > 1.5 and h > 3: return (10, 'xz')
    if part == 'Reactor' and name == 'Backing': return (7, 'xz')
    if part == 'Server' and w > 2: return (7, 'xz')
    if part in ('Arcade', 'Candy') and color == 'Glacier | porcelain' and h > .8:
        return (10, 'xz')
    if part == 'Desk' and color == 'Beech': return (15, 'xy')
    if part == 'Service' and w > 1 and color == 'Glacier | porcelain': return (10, 'xz')
    if part == 'Shelf' and color == 'Beech': return (15, 'xz')
    if part == 'Freight' and color == 'Caution': return (0, 'xy')
    if part in ('Pads', 'Shelf') and color == 'Cerulean' and h > .25:
        return (11, 'xy' if d > h else 'xz')


def project(model, part, source, material, points):
    name = source.split('.')[0]
    color = material.name
    if material['signal'] < .36: return None
    low = Vector(tuple(map(min, zip(*points))))
    high = Vector(tuple(map(max, zip(*points))))
    span = high - low
    if model == 'CampusKit':
        entry = campus(part, name, color, span)
    else:
        entry = MACHINES[model].get(name)
        if name == 'Vane' and color != 'Glacier | porcelain': return None
        if name == 'Fin' and color != 'Iris': return None
        if name == 'Segmented cowl' and color == 'Rescue | vermilion':
            entry = (6, 'cowl')
    if not entry: return None
    slot, plane = entry
    row, col = divmod(slot, 4)
    coords = []
    for p in points:
        x, y, z = [(p[k]-low[k])/max(span[k], .0001) for k in range(3)]
        if plane == 'canopy':
            # Project along the combat viewing angle across the rounded crowns.
            u, v = x, .50*y + .50*z
        elif plane == 'cowl':
            # Unroll the two red arcs around each fan so the twin stripes wrap
            # the outer edge without splitting at the widest point.
            dx, dy = abs(p.x)-.672, p.y-.067
            angle = degrees(atan2(dy, dx))
            along = (angle+136)/79 if angle<0 else (angle-26)/96
            u = .55*(hypot(dx, dy)-.26)/.104 + .45*(1-z)
            v = 1-along
        elif plane == 'gate':
            # Both halves of one sliding glass door share a single reflection.
            u, v = .5 + p.x/4.45, (p.z-.86)/1.63
        elif plane == 'xz': u, v = x, z
        elif plane == 'yz': u, v = y, z
        else: u, v = x, y
        if name in ('Fin', 'Vane') and part.endswith('L'): u = 1-u
        # Leave a gutter for the combat camera's anisotropic mip samples.
        u, v = [max(0, min(1, t)) for t in (u, v)]
        coords.append(((col+.055+.89*u)/4, (3-row+.055+.89*v)/4))
    return coords, {'xy': 2, 'yz': 0, 'xz': 1, 'gate': 1}.get(plane)
