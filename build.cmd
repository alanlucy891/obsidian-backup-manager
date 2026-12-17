@echo off
setlocal
cd /d "%~dp0"
set "fw=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fw%\csc.exe" /nologo /optimize+ /target:winexe /out:NotesManager.exe /lib:"%fw%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Xml.Linq.dll,Microsoft.CSharp.dll /resource:Main.xaml,Main.xaml Manager.cs
