@echo off
setlocal
cd /d "%~dp0..\.."
if "%UNITY_PLUGIN_API%"=="" set "UNITY_PLUGIN_API=C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Data\PluginAPI"
if not exist "Assets\Plugins\x86_64" mkdir "Assets\Plugins\x86_64"
if not exist "Logs\Art" mkdir "Logs\Art"
cl /nologo /O2 /MT /EHsc /LD /std:c++17 /I"%UNITY_PLUGIN_API%" Tools\Art\GpuClock.cpp /FoLogs\Art\GpuClock.obj /link /OUT:Assets\Plugins\x86_64\TotoGpuClock.dll /IMPLIB:Logs\Art\GpuClock.lib
