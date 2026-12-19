"""Prism guard only. Preserve the donor rotations and all referenced object IDs."""


def add_tactical_slots(objects):
    by_name = {o.peek_name(): o for o in objects if o.type.name == "GameObject"}
    for old, new in (
        ("mod_tactical", "mod_tactical_000"),
        ("mod_mount_002", "mod_tactical_001"),
    ):
        assert new not in by_name
        obj = by_name[old]
        go = obj.read_typetree()
        go["m_Name"] = new
        obj.save_typetree(go)
        if old == "mod_mount_002":
            (transform,) = (
                o
                for o in objects
                if o.type.name == "Transform"
                and o.read().m_GameObject.path_id == obj.path_id
            )
            t = transform.read_typetree()
            # Front rail, in front of CQR. Same seating depth as the lower Picatinny grip.
            t["m_LocalPosition"].update(x=0.0, y=-0.01513217, z=0.447)
            transform.save_typetree(t)
