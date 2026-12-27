#!/bin/bash
cd /home/claude/story; B=blender
echo 0 > /tmp/none.txt
$B -b --factory-startup -P tools/set_yard.py -- 4 /tmp/none.txt 2>&1 | grep -E "Error|Trace|line |TRIS"
python3 tools/bake.py cfg/yard.json
echo YARD DONE
$B -b --factory-startup -P tools/set_room.py -- 4 2>&1 | grep -E "Error|Trace|line |TRIS"
python3 tools/bake.py cfg/room.json
echo ROOM DONE
