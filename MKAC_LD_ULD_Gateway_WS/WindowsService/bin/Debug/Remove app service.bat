@ECHO OFF
echo Remove Win Service...
echo ---------------------------------------------------
sc stop "[MKAC] Load Unload Gateway WS"
echo ---------------------------------------------------
sc delete "[MKAC] Load Unload Gateway WS"
pause
echo Done.