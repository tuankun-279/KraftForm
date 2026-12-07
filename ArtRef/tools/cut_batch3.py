"""Cut Codex art batch 3 (the paper triangle of the screen transition and the level-clear burst).

    python ArtRef/tools/cut_batch3.py

Input (gitignored, made with `codex exec`, prompt in ArtRef/prompts/raw17_tri_paper.txt): ArtRef/raw17_tri_paper.png,
a 2 x 2 sheet of the same white paper triangle on magenta. The first cell is keyed, trimmed and turned into a white
mask that keeps its fold shading (the game tints it by a piece-colour theme role). Output:
Assets/Game/Art/UI/Fx/ui_tri_paper.png.
"""
import os

from cut_batch1 import UI, key_magenta, load
from cut_batch2 import save_rgba, to_white, trim

FX = os.path.join(UI, "Fx")


def main():
    src = load("raw17_tri_paper.png")
    if src is None:
        return
    h, w = src.shape[:2]
    rgb, a = key_magenta(src[4:h // 2 - 4, 4:w // 2 - 4])
    rgb, a = trim(rgb, a)
    save_rgba(to_white(rgb, a), a, os.path.join(FX, "ui_tri_paper.png"), longest=96)


if __name__ == "__main__":
    main()
