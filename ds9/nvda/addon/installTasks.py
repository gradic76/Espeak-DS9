# eSpeak DS9 for NVDA: install tasks.
# When the eSpeak DS9 installer's component "NVDA settings" was chosen, it leaves
# HKCU\Software\Nemoviz\eSpeak DS9, NvdaApplySettings = 1. On installing the add-on, NVDA then
# gets the settings with which the voice gets the symbols as they are written (author, 2026-12-29):
# the add-on's symbol dictionary "ds9" on, the CLDR dictionary off (emoji named and counted by the
# voice), Unicode normalization off (it turns superscript 2 into 2 and the trade mark sign into TM
# before any dictionary). Without the mark nothing in NVDA's configuration is changed.
# Done here, inside NVDA, because NVDA writes its configuration back when it exits.
import config
from logHandler import log


def _takeMark():
	try:
		import winreg

		with winreg.OpenKey(
			winreg.HKEY_CURRENT_USER,
			r"Software\Nemoviz\eSpeak DS9",
			0,
			winreg.KEY_READ | winreg.KEY_SET_VALUE,
		) as k:
			try:
				value = winreg.QueryValueEx(k, "NvdaApplySettings")[0]
			except OSError:
				return False
			winreg.DeleteValue(k, "NvdaApplySettings")
			return bool(value)
	except OSError:
		return False


def onInstall():
	if not _takeMark():
		return
	speech = config.conf["speech"]
	try:
		dictionaries = [d for d in speech["symbolDictionaries"] if d != "cldr"]
		if "ds9" not in dictionaries:
			dictionaries.append("ds9")
		speech["symbolDictionaries"] = dictionaries
	except Exception:
		log.error("eSpeak DS9: symbol dictionaries not changed", exc_info=True)
	try:
		speech["unicodeNormalization"] = "disabled"
	except Exception:
		log.error("eSpeak DS9: Unicode normalization not changed", exc_info=True)
	try:
		config.conf.save()
	except Exception:
		log.error("eSpeak DS9: configuration not saved", exc_info=True)
	log.info("eSpeak DS9: NVDA settings for the voice applied (symbol dictionary ds9, CLDR off, normalization off)")
