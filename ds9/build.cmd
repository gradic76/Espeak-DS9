@echo off
rem Builds the x64 SAPI5 engine (espeak_sapi.dll) and the x64 command-line
rem program (espeak.exe) from the original eSpeak sources.
rem Must run in an x64 MSVC developer environment (vcvars64).
rem Follows the original procedure from platforms\windows\*\!ReadMe.txt:
rem the shared src files are copied next to the Windows-specific headers,
rem which replace the Linux versions (speech.h, StdAfx.h). The dummy
rem stdint.h is not copied: modern MSVC has a real one.
setlocal
set ROOT=%~dp0..
set OUT=%ROOT%\out
set CFLAGS=/nologo /c /O2 /MT /W3 /EHsc /DWIN32 /D_WINDOWS /DNDEBUG /D_CRT_SECURE_NO_WARNINGS /D_CRT_NONSTDC_NO_WARNINGS /we4311 /we4312

if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%\sapi\src" "%OUT%\cmd\src" "%OUT%\dist" || exit /b 1

echo === SAPI5 engine ===
copy /y "%ROOT%\src\*.cpp" "%OUT%\sapi\src" >nul || exit /b 1
copy /y "%ROOT%\src\*.h" "%OUT%\sapi\src" >nul || exit /b 1
copy /y "%ROOT%\platforms\windows\windows_sapi\src\speech.h" "%OUT%\sapi\src" >nul || exit /b 1
copy /y "%ROOT%\platforms\windows\windows_sapi\src\StdAfx.h" "%OUT%\sapi\src" >nul || exit /b 1
for %%f in (stdafx.cpp stdafx.h ttseng.cpp ttseng.def ttseng.idl ttseng.rc ttsengobj.cpp ttsengobj.h ttsengobj.rgs ttsengver.h resource.h version.rc2) do copy /y "%ROOT%\platforms\windows\windows_sapi\%%f" "%OUT%\sapi" >nul || exit /b 1

pushd "%OUT%\sapi"
midl /nologo /env x64 /h TtsEng.h /iid TtsEng_i.c /tlb TtsEng.tlb ttseng.idl || exit /b 1
rc /nologo /fo ttseng.res ttseng.rc || exit /b 1
cl %CFLAGS% /D_USRDLL /D_ATL_STATIC_REGISTRY stdafx.cpp ttseng.cpp ttsengobj.cpp || exit /b 1
for %%f in (compiledict dictionary intonation klatt numbers phonemelist readclause setlengths sonic speak_lib synth_mbrola synthdata synthesize tr_languages translate voices wavegen) do cl %CFLAGS% /D_USRDLL /Fo%%f.obj src\%%f.cpp || exit /b 1
link /nologo /DLL /MACHINE:X64 /DEF:ttseng.def /OUT:espeak_sapi.dll *.obj ttseng.res kernel32.lib user32.lib advapi32.lib ole32.lib oleaut32.lib uuid.lib sapi.lib || exit /b 1
rem Trace build of the SAPI engine: logs to C:\ds9\out\trace.txt (Sandbox tests only).
cl %CFLAGS% /D_USRDLL /D_ATL_STATIC_REGISTRY /DDS9_TRACE /Fottsengobj_trace.obj ttsengobj.cpp || exit /b 1
link /nologo /DLL /MACHINE:X64 /DEF:ttseng.def /OUT:espeak_sapi_trace.dll stdafx.obj ttseng.obj ttsengobj_trace.obj compiledict.obj dictionary.obj intonation.obj klatt.obj numbers.obj phonemelist.obj readclause.obj setlengths.obj sonic.obj speak_lib.obj synth_mbrola.obj synthdata.obj synthesize.obj tr_languages.obj translate.obj voices.obj wavegen.obj ttseng.res kernel32.lib user32.lib advapi32.lib ole32.lib oleaut32.lib uuid.lib sapi.lib || exit /b 1
rem Test program: drives the same library objects as the SAPI wrapper, without SAPI.
copy /y "%ROOT%\ds9\tests\marktest.cpp" . >nul || exit /b 1
cl %CFLAGS% marktest.cpp || exit /b 1
link /nologo /MACHINE:X64 /SUBSYSTEM:CONSOLE /OUT:marktest.exe marktest.obj compiledict.obj dictionary.obj intonation.obj klatt.obj numbers.obj phonemelist.obj readclause.obj setlengths.obj sonic.obj speak_lib.obj synth_mbrola.obj synthdata.obj synthesize.obj tr_languages.obj translate.obj voices.obj wavegen.obj kernel32.lib user32.lib advapi32.lib || exit /b 1
popd

echo === Command-line program ===
copy /y "%ROOT%\src\*.cpp" "%OUT%\cmd\src" >nul || exit /b 1
copy /y "%ROOT%\src\*.h" "%OUT%\cmd\src" >nul || exit /b 1
copy /y "%ROOT%\platforms\windows\windows_cmd\src\speech.h" "%OUT%\cmd\src" >nul || exit /b 1
copy /y "%ROOT%\platforms\windows\windows_cmd\StdAfx.h" "%OUT%\cmd" >nul || exit /b 1

pushd "%OUT%\cmd"
for %%f in (compiledict dictionary intonation klatt numbers phonemelist readclause setlengths sonic speak synth_mbrola synthdata synthesize tr_languages translate voices wavegen) do cl %CFLAGS% /D_CONSOLE /Fo%%f.obj src\%%f.cpp || exit /b 1
link /nologo /MACHINE:X64 /SUBSYSTEM:CONSOLE /OUT:espeak.exe *.obj kernel32.lib user32.lib advapi32.lib winmm.lib || exit /b 1
popd

echo === Package ===
copy /y "%OUT%\sapi\espeak_sapi.dll" "%OUT%\dist" >nul || exit /b 1
copy /y "%OUT%\cmd\espeak.exe" "%OUT%\dist" >nul || exit /b 1
xcopy /e /i /q /y "%ROOT%\espeak-data" "%OUT%\dist\espeak-data" >nul || exit /b 1
copy /y "%ROOT%\License.txt" "%OUT%\dist" >nul || exit /b 1
mkdir "%OUT%\tests" || exit /b 1
copy /y "%OUT%\sapi\marktest.exe" "%OUT%\tests" >nul || exit /b 1
copy /y "%OUT%\sapi\espeak_sapi_trace.dll" "%OUT%\tests" >nul || exit /b 1
echo Build OK
endlocal
