# eSpeak DS9 for NVDA: install tasks.
# Applies the NVDA settings for the voice when the eSpeak DS9 installer asked for them
# (see synthDrivers/espeakDS9/_ds9settings.py). Done inside NVDA, because NVDA writes its
# configuration back when it exits.
import importlib.util
import os

from logHandler import log


def onInstall():
	path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "synthDrivers", "espeakDS9", "_ds9settings.py")
	try:
		spec = importlib.util.spec_from_file_location("eSpeakDS9_settings", path)
		module = importlib.util.module_from_spec(spec)
		spec.loader.exec_module(module)
		module.applyIfMarked()
	except Exception:
		log.error("eSpeak DS9: NVDA settings not applied on install", exc_info=True)
