@echo off
set xmloutput="Data/Employees_output.xml"
set /p xmlpath="Enter XML file path: "
if not exist "%xmlpath%" (
    echo File not found!
    pause
    exit
)

if not exist "Employees.xslt" (
    echo Employees.xslt not found!
    pause
    exit
)

powershell -Command "$xslt = New-Object System.Xml.Xsl.XslCompiledTransform; $xslt.Load('Employees.xslt'); $xslt.Transform('%xmlpath%', '%xmloutput%');"
echo Done! Output saved to %xmloutput%
pause