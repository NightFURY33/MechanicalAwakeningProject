"""Import selected Nasha city park sprites into this game project."""
from pathlib import Path
import re, shutil, uuid

root = Path(__file__).resolve().parents[1]
pack = Path('D:/Downloads/nashas_modern_city_free_city_park_v1.0')
dest = root / 'Assets/Art/Level2/ParkPeople'
dest.mkdir(parents=True, exist_ok=True)
choices = {
    'DogWalker': ('park_visitors', 'dog_walker_in_a_mint_jacket_with_a_brown_dachshund_on_a_leash.png'),
    'Photographer': ('park_visitors', 'photographer_with_a_big_camera_on_a_strap.png'),
    'Jogger': ('park_visitors', 'jogger_in_a_teal_running_vest_and_black_leggings.png'),
    'Couple': ('park_visitors', 'old_couple_in_matching_blue_coats_strolling.png'),
    'Barista': ('park_visitors', 'coffee_cart_barista_in_a_teal_apron_holding_two_paper_cups.png'),
    'Guitarist': ('park_people_resting_and_playing', 'man_in_a_denim_shirt_sitting_and_playing_an_acoustic_guitar.png'),
}
def guid(s): return uuid.uuid5(uuid.NAMESPACE_URL, 'mechanical-awakening/park-people/' + s).hex
template = (root / 'Assets/Art/Level2/Generated/FastRunner.png.meta').read_text(encoding='utf-8-sig')
for name, (folder, filename) in choices.items():
    target = dest / (name + '.png')
    if target.exists(): continue
    shutil.copyfile(pack / 'sprites' / folder / filename, target)
    meta = re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: ' + guid(name), template, count=1)
    meta = re.sub(r'(?m)^(\s*spriteID:) [0-9a-f]+', r'\g<1> ' + guid(name+'/sprite'), meta)
    meta = re.sub(r'spritePixelsToUnits: \d+', 'spritePixelsToUnits: 64', meta)
    Path(str(target)+'.meta').write_text(meta, encoding='utf-8')
if not (dest/'License.txt').exists(): shutil.copyfile(pack/'LICENSE.txt', dest/'License.txt')
folder_meta = Path(str(dest)+'.meta')
if not folder_meta.exists():
    meta = (root/'Assets/Art/Level2/Generated.meta').read_text(encoding='utf-8-sig')
    folder_meta.write_text(re.sub(r'(?m)^guid: [0-9a-f]+', 'guid: '+guid('folder'), meta, count=1), encoding='utf-8')
