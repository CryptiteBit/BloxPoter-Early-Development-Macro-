@echo off
color 3
title BloxPoter
powershell -NoProfile -Command "Add-Type -AssemblyName PresentationCore,PresentationFramework; [System.Windows.MessageBox]::Show('sorry but current version of BloxPoter does not include custom tools service because its still in early development.     (Err.NetReach_BloxPoter-UpdateService""ChUpdate.dll"" wasnt found)', 'BloxPoter', 'OK', 'Information')"
exit