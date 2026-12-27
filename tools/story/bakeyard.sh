#!/bin/bash
cd /home/claude/story; B=/tmp/blender/blender-4.3.2-linux-x64/blender
$B -b --factory-startup -P tools/set_yard.py -- 4 /tmp/none.txt 2>&1 | grep -E "Error|Trace|line |TRIS"
python3 tools/bake.py cfg/yard.json
echo YARD DONE
