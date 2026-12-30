# eSpeak DS9 for NVDA: new version check (author, 2026-12-30).
# NVDA's own notice of add-on updates covers only add-ons from its Add-on Store, so this add-on asks
# GitHub itself: once a day, a minute after NVDA starts, in the background. When a newer release
# exists it asks "eSpeak DS9 has a new version ... Install it?"; Yes downloads the add-on and hands it to
# NVDA's own installation (NVDA's confirmation, then its offer to restart NVDA).
# Off when NVDA's add-on store setting "Automatic updates" is "Disabled", and on secure screens.
import json
import os
import ssl
import tempfile
import threading
import time
import urllib.request

import addonHandler
import globalPluginHandler
import globalVars
import config
import gui
import wx
from logHandler import log

addonHandler.initTranslation()

_API = "https://api.github.com/repos/gradic76/Espeak-DS9/releases/latest"
_ASSET = "eSpeakDS9.nvda-addon"
_KEY = r"Software\Nemoviz\eSpeak DS9"
_DAY_VALUE = "NvdaUpdateCheckDay"


def _version(text):
	parts = []
	for p in text.strip().lstrip("vV").split("."):
		try:
			parts.append(int(p))
		except ValueError:
			break
	return tuple(parts + [0] * (3 - len(parts)))


def _today():
	t = time.localtime()
	return t.tm_year * 10000 + t.tm_mon * 100 + t.tm_mday


def _dueToday():
	"""True once a day: the day of the last check is kept in HKCU (shared key with the SAPI voice)."""
	try:
		import winreg

		with winreg.CreateKey(winreg.HKEY_CURRENT_USER, _KEY) as k:
			try:
				if winreg.QueryValueEx(k, _DAY_VALUE)[0] == _today():
					return False
			except OSError:
				pass
			winreg.SetValueEx(k, _DAY_VALUE, 0, winreg.REG_DWORD, _today())
			return True
	except OSError:
		return False


def _enabled():
	if globalVars.appArgs.secure:
		return False
	try:
		return config.conf["addonStore"]["automaticUpdates"] != "disabled"
	except Exception:
		return True


def _open(req, timeout):
	"""HTTPS with the certificates NVDA carries (certifi, as its Add-on Store): Python's own view of the
	Windows certificate store may lack the root GitHub uses (measured in Windows Sandbox, 2026-12-30)."""
	try:
		import certifi

		return urllib.request.urlopen(req, timeout=timeout, context=ssl.create_default_context(cafile=certifi.where()))
	except ImportError:
		return urllib.request.urlopen(req, timeout=timeout)


def _latest():
	req = urllib.request.Request(_API, headers={"User-Agent": "eSpeakDS9-NVDA", "Accept": "application/vnd.github+json"})
	with _open(req, 15) as r:
		data = json.loads(r.read().decode("utf-8"))
	url = None
	for a in data.get("assets", []):
		if a.get("name") == _ASSET:
			url = a.get("browser_download_url")
	return data.get("tag_name", "").lstrip("vV"), url


class GlobalPlugin(globalPluginHandler.GlobalPlugin):
	def __init__(self):
		super().__init__()
		if _enabled():
			self._timer = threading.Timer(60, self._check)   # after NVDA's own add-on update notice (about 30 s)
			self._timer.daemon = True
			self._timer.start()

	def terminate(self):
		t = getattr(self, "_timer", None)
		if t:
			t.cancel()
		super().terminate()

	def _check(self):
		try:
			if not _dueToday():
				return
			addon = addonHandler.getCodeAddon()
			current = addon.manifest["version"]
			tag, url = _latest()
			if not tag or not url or _version(tag) <= _version(current):
				return
			wx.CallAfter(self._ask, tag, current, url)
		except Exception:
			log.debugWarning("eSpeak DS9: new version check failed", exc_info=True)

	def _ask(self, tag, current, url):
		# Translators: asked at NVDA's start when a newer eSpeak DS9 add-on exists on GitHub.
		text = _("eSpeak DS9 has a new version: {new} (you have {current}). Install it now?").format(new=tag, current=current)
		if gui.messageBox(text, "eSpeak DS9", wx.YES_NO | wx.ICON_QUESTION) != wx.YES:
			return
		threading.Thread(target=self._download, args=(url,), daemon=True).start()

	def _download(self, url):
		try:
			path = os.path.join(tempfile.gettempdir(), _ASSET)
			req = urllib.request.Request(url, headers={"User-Agent": "eSpeakDS9-NVDA"})
			with _open(req, 60) as r, open(path, "wb") as f:
				f.write(r.read())
			wx.CallAfter(self._install, path)
		except Exception:
			log.error("eSpeak DS9: download of the new version failed", exc_info=True)
			# Translators: shown when the new version could not be downloaded.
			wx.CallAfter(gui.messageBox, _("The new version of eSpeak DS9 could not be downloaded. Try again later."), "eSpeak DS9", wx.OK | wx.ICON_WARNING)

	def _install(self, path):
		# NVDA's own path, as when an add-on file is opened: its confirmation, installation and the offer to restart
		from gui import addonGui

		addonGui.handleRemoteAddonInstall(path)
