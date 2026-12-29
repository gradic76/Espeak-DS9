# eSpeak DS9 for NVDA: NVDA settings with which the voice gets the symbols as they are written.
# When the eSpeak DS9 installer's component "NVDA DS9 dictionary" was chosen, it leaves
# HKCU\Software\Nemoviz\eSpeak DS9, NvdaApplySettings = 1. The settings are then applied once
# (author, 2026-12-29): the add-on's symbol dictionary "ds9" on, the CLDR dictionary off (emoji named
# and counted by the voice), Unicode normalization off (it turns superscript 2 into 2 and the trade
# mark sign into TM before any dictionary). Without the mark nothing in NVDA's configuration changes.
# Called from installTasks.onInstall and, because NVDA does not run the install task when the same
# add-on version is already installed, also when NVDA loads the synthesizer.
import config
from logHandler import log

_KEY = r"Software\Nemoviz\eSpeak DS9"
_VALUE = "NvdaApplySettings"


def _hasMark():
	try:
		import winreg

		with winreg.OpenKey(winreg.HKEY_CURRENT_USER, _KEY) as k:
			return bool(winreg.QueryValueEx(k, _VALUE)[0])
	except OSError:
		return False


def _clearMark():
	try:
		import winreg

		with winreg.OpenKey(winreg.HKEY_CURRENT_USER, _KEY, 0, winreg.KEY_SET_VALUE) as k:
			winreg.DeleteValue(k, _VALUE)
	except OSError:
		pass


def _normalizationOff(current):
	# The setting is a config.featureFlag.FeatureFlag(value, behaviorOfDefault); NVDA code calls its
	# methods, so it must stay that type. Keep the default behaviour, change the value.
	return type(current)(type(current.value).DISABLED, current.behaviorOfDefault)


def applyIfMarked():
	if not _hasMark():
		return False
	# Only into the base configuration: with a configuration profile active the change would go
	# into that profile. The mark stays and the next load tries again.
	try:
		if len(config.conf.profiles) > 1:
			log.info("eSpeak DS9: a configuration profile is active, NVDA settings left for later")
			return False
	except Exception:
		pass
	speech = config.conf["speech"]
	try:
		dictionaries = [d for d in speech["symbolDictionaries"] if d != "cldr"]
		if "ds9" not in dictionaries:
			dictionaries.append("ds9")
		speech["symbolDictionaries"] = dictionaries
	except Exception:
		log.error("eSpeak DS9: symbol dictionaries not changed", exc_info=True)
	try:
		speech["unicodeNormalization"] = _normalizationOff(speech["unicodeNormalization"])
	except Exception:
		log.error("eSpeak DS9: Unicode normalization not changed", exc_info=True)
	try:
		import characterProcessing

		characterProcessing.clearSpeechSymbols()
	except Exception:
		pass
	try:
		config.conf.save()
	except Exception:
		log.error("eSpeak DS9: configuration not saved", exc_info=True)
	_clearMark()
	log.info("eSpeak DS9: NVDA settings for the voice applied (symbol dictionary ds9, CLDR off, normalization off)")
	return True
