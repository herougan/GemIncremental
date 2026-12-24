"""Where designs sign up. gem(id, ...) options:
w, h   largest diameter and height of the floating part (tiles); the tier's default when left out
gap    clear air between plinth and stone
base   keyword arguments for plinths.plinth, or a function returning a custom base
look   thumbnail glass settings: trans (how clear), rough, glow (inner light)"""
GEMS = {}


def gem(id, **opt):
    def reg(fn): assert id not in GEMS, id; GEMS[id] = (fn, opt); return fn
    return reg
