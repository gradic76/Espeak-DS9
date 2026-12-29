# pack.py -- makes the NVDA add-on eSpeak DS9 (.nvda-addon, a zip) from the add-on sources in
# ds9/nvda/addon and the two engine builds (the x64 and x86 artifacts of the build).
# Usage: python ds9/nvda/pack.py <x64 dist> <x86 dist> <output .nvda-addon>
import os
import sys
import zipfile

here = os.path.dirname(os.path.abspath(__file__))
x64, x86, out = sys.argv[1:4]
driver = "synthDrivers/espeakDS9/"

with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
	src = os.path.join(here, "addon")
	for root, dirs, files in os.walk(src):
		dirs[:] = [d for d in dirs if d != "__pycache__"]
		for f in files:
			p = os.path.join(root, f)
			z.write(p, os.path.relpath(p, src).replace("\\", "/"))
	z.write(os.path.join(x64, "espeak_ds9.dll"), driver + "x64/espeak_ds9.dll")
	z.write(os.path.join(x86, "espeak_ds9.dll"), driver + "x86/espeak_ds9.dll")
	data = os.path.join(x64, "espeak-data")
	for root, dirs, files in os.walk(data):
		for f in files:
			p = os.path.join(root, f)
			z.write(p, driver + "espeak-data/" + os.path.relpath(p, data).replace("\\", "/"))
	# eSpeak and eSpeak DS9 are GPL version 3; NVDA's driver code is GPL version 2 or later, used under version 3
	z.write(os.path.join(x64, "License.txt"), "COPYING.txt")
print(out, os.path.getsize(out), "bytes")
