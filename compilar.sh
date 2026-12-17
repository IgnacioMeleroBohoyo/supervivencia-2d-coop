#!/bin/sh
set -e
mkdir -p out
find src -name "*.java" > out/fuentes.txt
javac -d out @out/fuentes.txt
echo "Main-Class: com.ignacio.supervivencia.Main" > out/manifest.mf
jar cfm supervivencia-2d-coop.jar out/manifest.mf -C out .
echo "Creado supervivencia-2d-coop.jar"
