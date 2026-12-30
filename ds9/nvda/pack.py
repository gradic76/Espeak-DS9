# pack.py -- makes the NVDA add-on eSpeak DS9 (.nvda-addon, a zip) from the add-on sources in
# ds9/nvda/addon and the two engine builds (the x64 and x86 artifacts of the build).
# Usage: python ds9/nvda/pack.py <x64 dist> <x86 dist> <output .nvda-addon>
import os
import sys
import zipfile

import ast
import struct

here = os.path.dirname(os.path.abspath(__file__))


def mo(po_file):
	"""A GNU .mo file from a simple .po (msgid/msgstr, one-line or continued strings; no plurals)."""
	entries, key, cur, which = {}, None, None, None
	for line in open(po_file, encoding="utf-8"):
		line = line.strip()
		if line.startswith("msgid "):
			if key is not None and cur is not None:
				entries[key] = cur
			key, cur, which = ast.literal_eval(line[6:]), None, "id"
		elif line.startswith("msgstr "):
			cur, which = ast.literal_eval(line[7:]), "str"
		elif line.startswith('"'):
			if which == "id":
				key += ast.literal_eval(line)
			else:
				cur += ast.literal_eval(line)
	if key is not None and cur is not None:
		entries[key] = cur
	keys = sorted(entries)
	ids = [k.encode("utf-8") for k in keys]
	strs = [entries[k].encode("utf-8") for k in keys]
	n = len(keys)
	o_ids, o_strs = 7 * 4, 7 * 4 + n * 8
	data_start = o_strs + n * 8
	idtab, strtab, blob = [], [], b""
	for s in ids:
		idtab.append((len(s), data_start + len(blob)))
		blob += s + b"\0"
	for s in strs:
		strtab.append((len(s), data_start + len(blob)))
		blob += s + b"\0"
	out = struct.pack("<7I", 0x950412DE, 0, n, o_ids, o_strs, 0, 0)
	for l, o in idtab + strtab:
		out += struct.pack("<2I", l, o)
	return out + blob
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
	# translations: locale/<lang>/LC_MESSAGES/nvda.po compiled to nvda.mo, as NVDA reads them
	loc = os.path.join(here, "locale")
	for lang in sorted(os.listdir(loc)):
		po = os.path.join(loc, lang, "LC_MESSAGES", "nvda.po")
		if os.path.isfile(po):
			z.writestr("locale/%s/LC_MESSAGES/nvda.mo" % lang, mo(po))
	# eSpeak and eSpeak DS9 are GPL version 3; NVDA's driver code is GPL version 2 or later, used under version 3
	z.write(os.path.join(x64, "License.txt"), "COPYING.txt")
	# eSpeak NG variants, NVDA's driver code, Unicode CLDR names (Unicode License V3 travels with the data)
	z.write(os.path.join(here, "..", "..", "ThirdPartyNotices.txt"), "ThirdPartyNotices.txt")
print(out, os.path.getsize(out), "bytes")
