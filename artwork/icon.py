# Makes the icons of the app from icon.svg.
# /// script
# requires-python = "==3.13.*"
# dependencies = ["resvg-py", "pillow"]
# ///
import io
from pathlib import Path
from PIL import Image
from resvg_py import svg_to_bytes

here = Path(__file__).parent
assets = here.parent / "src/Mastermind/Assets"
svg = (here / "icon.svg").read_text()

def icon(size):
    return Image.open(io.BytesIO(bytes(svg_to_bytes(svg_string=svg, width=size, height=size)))).convert("RGBA")

def save(name, size, width=None, height=None):
    image = Image.new("RGBA", (width or size, height or size))
    image.paste(icon(size), ((image.width - size) // 2, (image.height - size) // 2))
    image.save(assets / f"{name}.png", optimize=True)

save("StoreLogo", 50)
save("LockScreenLogo.scale-200", 48)
save("Square44x44Logo.scale-200", 88)
save("Square150x150Logo.scale-200", 200, 300, 300)
save("Wide310x150Logo.scale-200", 200, 620, 300)
save("SplashScreen.scale-200", 300, 1240, 600)

sizes = [16, 24, 32, 48, 256]
for size in sizes:
    save(f"Square44x44Logo.targetsize-{size}_altform-unplated", size)
icon(256).save(assets / "Mastermind.ico", sizes=[(s, s) for s in sizes], append_images=[icon(s) for s in sizes[:-1]])
