F=/c/Windows/Microsoft.NET/Framework64/v4.0.30319
MSYS2_ARG_CONV_EXCL='*' $F/csc.exe /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32manifest:Asistan.manifest /resource:Pencere.xaml,Pencere.xaml \
 /lib:"C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319,C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\WPF" \
 /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:UIAutomationTypes.dll /r:UIAutomationProvider.dll \
 /out:Asistan.exe Cekirdek.cs Widget.cs
