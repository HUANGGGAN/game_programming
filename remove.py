from collections import deque
from pathlib import Path
import sys
from PIL import Image


def clear_background(
    input_path: str, output_path: str, tolerance: int = 0
) -> None:
  """Set pixels connected to (0, 0) with matching color to transparent."""
  input_file = Path(input_path)
  output_file = Path(output_path)

  if not input_file.is_file():
    raise FileNotFoundError(f"Input file not found: {input_file}")

  if output_file.parent and not output_file.parent.exists():
    output_file.parent.mkdir(parents=True, exist_ok=True)

  if output_file.suffix.lower() != ".png":
    output_file = output_file.with_suffix(".png")

  with Image.open(input_file) as img:
    rgba = img.convert("RGBA")
    width, height = rgba.size
    pixels = rgba.load()

    target_r, target_g, target_b, _ = pixels[0, 0]
    visited = [[False] * width for _ in range(height)]
    queue = deque([(0, 0)])
    visited[0][0] = True

    while queue:
      x, y = queue.popleft()
      r, g, b, _ = pixels[x, y]

      if (
          abs(r - target_r) <= tolerance
          and abs(g - target_g) <= tolerance
          and abs(b - target_b) <= tolerance
      ):
        pixels[x, y] = (r, g, b, 0)

        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
          if 0 <= nx < width and 0 <= ny < height and not visited[ny][nx]:
            visited[ny][nx] = True
            queue.append((nx, ny))

    rgba.save(output_file, format="PNG")


def main() -> None:
  if len(sys.argv) not in (3, 4):
    print(
        "Usage: python3 remove_background.py <input_file> <output_file>"
        " [tolerance]",
        file=sys.stderr,
    )
    sys.exit(1)

  tolerance = int(sys.argv[3]) if len(sys.argv) == 4 else 0
  clear_background(sys.argv[1], sys.argv[2], tolerance=tolerance)


if __name__ == "__main__":
  main()
