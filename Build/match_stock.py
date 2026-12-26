"""Match the Strike stock to the receiver after building the Prism art bundle."""

from argparse import ArgumentParser
from pathlib import Path

import UnityPy


STOCK = "Sto_A_Strike_095_TranAttack_ni"
RECEIVER = "Rec_AR_MCX_044_TranAttack_ni"
CHANNELS = ("_SourceMetal", "_SourceRough", "_ShadowFillCurve")


def match_stock(source: Path, destination: Path) -> None:
    bundle = UnityPy.load(source.read_bytes())
    materials = {
        obj.peek_name(): obj
        for obj in bundle.objects
        if obj.type.name == "Material" and obj.peek_name() in (STOCK, RECEIVER)
    }
    stock = materials[STOCK].read_typetree()
    receiver = materials[RECEIVER].read_typetree()
    if stock["m_Shader"] != receiver["m_Shader"]:
        raise ValueError("Stock and receiver must share the Prism metal shader")

    # Only the fourth component controls the finish here. Keep the other
    # channels and the stock's own textures, masks and lettering intact.
    target = dict(stock["m_SavedProperties"]["m_Colors"])
    reference = dict(receiver["m_SavedProperties"]["m_Colors"])
    for channel in CHANNELS:
        target[channel]["a"] = reference[channel]["a"]

    materials[STOCK].save_typetree(stock)
    with destination.open("xb") as output:
        output.write(bundle.file.save(packer="lz4"))


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    match_stock(args.source, args.destination)
