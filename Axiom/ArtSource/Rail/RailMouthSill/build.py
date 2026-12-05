"""One half of the flush expansion cover where the rail floor meets the arena slab."""
from pathlib import Path
import sys
from wall_recess import panel
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"Architecture"))
import form as f

f.reset()
panel(lambda u, v, d: (12.8 + u, .015 + d, v), 18, 5.2, .019,
      cut=1.1, edging=.19, line_height=.20)
f.export("Rail", "RailMouthSill")
