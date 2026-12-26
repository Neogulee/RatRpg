# 생성 그림 프롬프트 (Retro Diffusion)

`tools/heroes_tea_src`, `tools/enemies_src`, `tools/world_src`의 원본을 만든 설정과 프롬프트. 새 그림을 같은 화풍으로 뽑을 때 그대로 쓰고 주인공 설명만 바꾼다.

## 공통 설정
- 모델·스타일: `rd_lite__default` (장당 $0.05, 크기와 무관). `remove_bg: true`, `upscale_output_factor: 1`, `num_images: 1`
- 프롬프트에 "pixel art"·"transparent background"는 쓰지 않는다(스타일과 `remove_bg`가 한다). 배경은 주인공과 대비되는 단색으로 적는다(옷이 초록이면 하늘색·분홍).
- 받은 그림은 파이썬이 게임 팔레트로 맞춘다(외곽선 `3a2420` 등). 생성본의 외곽선은 검정으로 나오는 일이 많다.

## 크기
| 대상 | 캔버스 | 결과 |
|---|---|---|
| 영웅 | 52×52 | 캐릭터 키 47~48px, 폭 34~41px → 게임의 40×48 칸에 맞음 |
| 적 | 40×36 | `tools/enemies36.py`와 같은 칸. 왼쪽을 보게 |
| 찻주전자 본부 | 96×72 | 실제 83×61, `hd_dock` 안에 (62, 13)부터 붙임 |

64×64로 뽑으면 캐릭터 키가 57px쯤 나와 게임 칸에 안 맞는다. 128px 이상은 몸이 길어지고 일러스트처럼 된다.

## 영웅 공통 틀
아래에서 `[옷]`, `[머리 장식]`, `[머리]`, `[눈 색]`, `[표정]`, `[소품]`, `[배경색]`만 바꾼다.

```
Super-deformed chibi moe anime girl sprite for a cute 2D idle RPG, seen from the front. She is a human girl with a
human face and smooth peach skin, not an animal: a kemonomimi girl who simply has two big round mouse ears on top of
her head and a thin pink tail. Only 2 heads tall: a huge round head that takes up half of her total height, on a tiny
short stubby human body with short arms and very short legs. Fully clothed as [옷]. [머리 장식]. The ears are equal in
size, light lavender-gray outside and pink inside. [머리], clearly darker than the ears. Huge round sparkling [눈 색]
anime eyes that fill a third of the face, set low and wide apart, each with one big white highlight; no nose at all;
[표정]; round pink blush spots on the cheeks. [소품]. Soft warm pastel color palette, soft dark-brown colored outlines,
simple flat two-tone cel shading with minimal detail, extremely cute kawaii look. The character fills the canvas: the
tops of her ears almost touch the top edge and her shoes almost touch the bottom edge, centered, never cropped. On a
plain [배경색] background, no ground, no floor, no shadow under feet.
```

| 영웅 (키) | 옷 | 머리 장식 | 머리 | 눈 | 소품 | 배경 |
|---|---|---|---|---|---|---|
| 지킴이 (`digger`) | a little teahouse waitress: a navy-blue knee-length dress with puffy short sleeves, a white frilled apron tied with a big yellow bow, white socks and tiny brown shoes | A small white frilled headband with a yellow ribbon sits in her hair | Chestnut-brown short bob hair with fluffy rounded bangs | warm amber | She holds one big round silver serving tray in front of her body with both hands, like a shield | light green |
| 투석꾼 (`slinger`) | a little teahouse delivery girl: a short moss-green capelet with a red clasp over a cream blouse, a brown pleated skirt, white socks and tiny brown boots, and one small leather delivery satchel worn across her body | Two big red ribbons tie her hair | Reddish-brown hair in two short fluffy twin tails with rounded bangs | cherry-red | She holds up one Y-shaped wooden slingshot in one raised hand (안 나왔음 — 새총은 손으로 그려 넣음) | light sky-blue |
| 약초사 (`herbalist`) | a little teahouse herbalist: a sage-green knee-length dress with long sleeves, a white frilled apron with one small leaf-shaped pocket, white socks and tiny brown shoes | A cream kerchief is tied over the back of her hair with one small green sprout tucked into it, leaving her bangs visible | Long soft cream-blonde hair with fluffy rounded bangs, flowing down past her shoulders | leaf-green | She holds one small round white teapot in both hands | light sky-blue |
| 불씨술사 (`embermage`) | a little hearth-keeper witch: a short charcoal-gray capelet fastened with a big orange bow over a charcoal dress with a white frilled hem, orange and charcoal striped socks, tiny dark boots | One tiny charcoal witch hat with an orange band is perched on top of her head between the ears, small enough that her hair stays fully visible | Straight glossy black hair in a hime cut with blunt bangs and long side locks | orange-amber | She holds one small lantern with a warm glowing orange flame in one hand, the other arm relaxed at her side | light green |

### 영웅 프롬프트에서 배운 것
- "mouse girl mascot"·"fur"라고 쓰면 옷 없는 동물 인형이 나온다 → "human girl … not an animal: a kemonomimi girl".
- "three-quarter view facing right"는 고개가 너무 돌아가 얼굴이 쏠리고 귀 크기가 달라졌다(64px, 초기 프롬프트 기준).
- 손 소품은 하나만. 여러 개면 뭉개진다. 작은 소품(새총)은 아예 안 나올 수 있다.
- "no nose at all"을 빼면 동물 코가 붙기도 한다.

## 적
```
A tiny cute garden slug enemy sprite for a cozy 2D idle RPG, side view facing left. A plump rounded mustard-yellow slug
body with a darker olive underside and a few pale cream spots on its back, two short eye stalks, big round dark shiny
eyes with one white highlight each, tiny pink blush spots, a small grumpy pouting mouth, a short glistening trail.
Chibi proportions, simple readable silhouette, soft warm pastel color palette, thick soft dark-brown outlines, simple
flat two-tone cel shading with minimal detail, kawaii storybook look. The creature fills the canvas and rests on the
bottom edge, never cropped. On a plain light pink background, no ground, no grass, no shadow.
```
참새는 둘째 문장을 이렇게: `A plump ball-shaped sparrow with warm brown feathers, a darker brown cap and wing, a cream belly and cheek, a small orange beak, big round dark shiny eyes with one white highlight each, tiny pink blush spots, an annoyed little frown, tiny orange feet, a short tail.`

몸 색 세 가지(주색·어두운색·포인트)가 뚜렷이 나뉘게 적어야 `enemies_gen.py`에서 a / A / z로 나누기 쉽다.

## 찻주전자 본부
```
A tiny cozy mouse teahouse built inside one giant round porcelain teapot standing on the ground, front view,
side-scrolling game building asset. The teapot body is a wide round cream-white porcelain dome with a band of small
blue painted flowers, a rounded lid on top with a red knob like a little roof, a short curved spout on the right side
and a round handle on the left side. Two small round windows glowing warm yellow on the body, a plain round wooden
door in the bottom center, a tiny red and white striped awning above the door, a small hanging wooden sign with a
teacup, flower pots by the wall. Soft warm pastel color palette, thick soft dark-brown outlines, simple flat two-tone
cel shading, cute storybook look. The teapot fills the canvas and sits exactly on the bottom edge, never cropped. On a
plain light pink background, no ground, no grass, no shadow.
```

## 적 28종 (2026-12-25, 종마다 2안 뽑아 하나 고름)
위 민달팽이 틀에서 첫 문장의 이름과 둘째 문장만 바꾼다. 날아다니는 종(박쥐·도깨비불)은 `side view facing left, flying/floating`, 끝 문장에서 `rests on the bottom edge`를 뺀다. 배경색은 몸 색과 대비되게(초록 몸 → light pink, 빨강·금색 → light sky-blue, 보라 → light yellow/green).

| 키 | 둘째 문장(요지) |
|---|---|
| beetle | plump round leaf-green beetle, glossy domed shell, darker line, pale lime spots, round cream face, curled antennae, six stubby legs |
| hopper | plump lime-green grasshopper, darker leaf-green back and wing case, pale yellow belly, one big bent hind leg, long antennae |
| toad_chief | very fat round toad sitting like a ball, grass-green bumpy body, darker back with warts, yellow-cream belly, tiny golden crown, puffed cheeks |
| gold_beetle / gold_shroom / gold_fish / gold_bat | 같은 종 설명에 `shiny polished gold … darker amber-gold … a small sparkle`, 표정은 happy smile (물고기는 입에 금화) |
| shroomling | walking mushroom, big cherry-red cap with white spots, cream stalk body with stubby feet, face on the stalk |
| spider | plump fuzzy dusky-purple ball body, darker plum back and legs, one rose-pink heart mark, eight stubby legs, two tiny fangs |
| mole_bandit | chubby upright mole, gray-brown fur, pink snout and claws, navy bandit eye mask and neckerchief, loot sack on the shoulder |
| puffball | round fluffy pale-lilac ball, darker purple underside, glowing pale yellow spore dots on top and drifting above, stubby feet |
| spider_queen | regal spider, plump magenta-purple abdomen, darker plum legs, golden diamond marks and a small crown, eyelashes, haughty smirk |
| roach | plump oval cockroach, glossy chestnut shell, darker back stripe, tan belly and face, long wavy antennae, mischievous grin |
| sludge | gooey dome slime, murky moss-green jelly, darker drips and puddle at its base, pale mint bubbles, half-lidded eyes |
| trap_golem | stocky golem of stone blocks and an old mousetrap: blue-gray body, slate joints, brass coiled spring and snap bar on its back |
| piranha | round chubby fish, steel-blue body, navy back and fins, cream belly, big underbite with tiny sharp teeth |
| sewer_croc (뱀장어) | thick chubby eel rearing in an S-coil, head raised at the left, teal-green scales, darker ridged back fin, cream belly, two fangs, narrowed eyes |
| cat_soldier | chubby orange tabby upright, cream muzzle, steel-blue tunic and small round helmet, short wooden spear pointing left, curled tail |
| cat_archer | chubby slate-gray cat upright, charcoal ears and tail tip, moss-green hooded cloak, small wooden bow drawn toward the left |
| furball | perfectly round fluffy fur ball with scruffy tufts, creamy off-white, beige shading, pink yarn strands, two tiny paws |
| empty_armor | small chubby suit of armor walking on its own: steel helmet with a dark visor slit and two glowing yellow eyes, red plume and sash |
| cat_captain | proud fluffy white cat upright, silver knight armor, long crimson cape, red plume, silver sword raised toward the left |
| lucky_cat | chubby golden beckoning cat sitting upright, one paw raised waving, red collar with a bell, big gold coin on its belly, sparkle |
| bat | plump fuzzy violet ball body, darker indigo wings spread wide, rose-pink inner ears, two tiny fangs |
| snake | chubby snake in a neat round coil, head raised at the left, olive yellow-green, darker zigzag back, pale yellow belly, red forked tongue |
| owl_sage | plump round owl scholar, tan-brown feathers, chocolate wings and ear tufts, cream chest, round glasses, sky-blue scarf, glowing sky-blue orb in its wing |
| wisp | teardrop spirit flame, sky-blue glowing body, darker azure outer flame and curling tail, white-hot core around the face, two ember sparks |
| great_owl | huge majestic round owl, pale cream-beige feathers, taupe-brown wings and big ear tufts, golden chest marks and a small crown, stern brows |

참새·뱀장어·독사는 게임이 좌우로 뒤집어 그리므로(`SpriteFactory.FacesRight`) `enemies_gen.FACES_RIGHT`가 오른쪽을 보게 내보낸다. 그림은 똑같이 왼쪽 보기로 뽑으면 된다.

## 다음 지역 입구 (64×60, 2안씩)
```
A cute [garden archway gate], front view, side-scrolling game building asset. [아치 설명]. The opening under the arch is
empty so the plain background shows through it. Soft warm pastel color palette, thick soft dark-brown outlines, simple
flat two-tone cel shading, cute storybook look. The arch fills the canvas and sits exactly on the bottom edge, never
cropped. On a plain [배경색] background, no ground, no grass, no shadow.
```
"배경이 문 안으로 비쳐 보인다"고 적으면 `remove_bg`가 문 안까지 지워 **속이 뚫린 아치**가 된다. 아치 설명: 들판 = white wooden trellis arch with ivy and pink roses, picket posts, hanging lantern, teacup-shaped sign / 버섯 숲 = two tall mushrooms leaning into an arch (red cap, purple cap), string of tiny lanterns, ferns / 하수도 = round brick drain arch of teal-gray mossy bricks, round iron grate door swung open, brass valve wheel, lamp / 고양이 성 = beige stone gate arch, crenellated top, two turrets with red cone roofs, raised portcullis, red banner with a white paw print / 부엉이 탑 = tall narrow indigo-violet stone doorway, pointed slate-blue roof, owl-eye round window, golden lantern, star ornaments, two steps. 하수도 그림은 등불 둘레에 배경 분홍이 남아 `world_hd.GATE_FIX`로 지운다.

## 찻잔 집 (건물 4 × 단계 3 = 12장, 한 장씩)
캔버스: 0단계 48×56, 1단계 60×64, 2단계 68×72.
```
A tiny cozy mouse-sized [blacksmith forge] house made from one giant upright porcelain teacup standing on the ground,
front view, side-scrolling game building asset. The cup is cream-white porcelain with a painted [orange] band below its
rim, the round cup handle sticks out on the left side, a small round wooden door in the bottom center of the cup.
[건물 소품]. [단계]. Soft warm pastel color palette, thick soft dark-brown outlines, simple flat two-tone cel shading,
cute storybook look. The house fills the canvas and sits exactly on the bottom edge, never cropped. On a plain light
green background, no ground, no grass, no shadow.
```
- 건물 소품: 대장간(orange) = gray stone chimney rising out of the cup with a glowing ember and smoke, tiny anvil / 훈련장(blue) = blue pennant on a pole rising out of the cup, round red-and-white archery target against the wall / 곡물창고(wheat-gold) = bundles of golden wheat sticking out like a thatched roof, tied grain sacks and acorns / 보물창고(rose-red) = heap of gold coins filling the cup, open treasure chest by the door.
- 단계: `A small plain single cup with no windows.` / `A medium cup with two small round windows glowing warm yellow.` / `A large fancy cup with two round windows glowing warm yellow and a small striped awning over the door.`
- "upside-down teacup"이라고 써도 바로 선 찻잔이 나왔다. 바로 선 쪽이 찻잔으로 더 잘 읽혀 그대로 쓴다. 밤에 빛날 창 자리는 `world_hd.HOUSE_WINDOWS`에 상자로 적는다(금화·밀도 노랑이라 색만으로는 못 고른다).

## 길 잃은 아기 쥐 (36×36, 2안)
영웅 공통 틀에서 `toddler girl`, `a tiny human baby girl … kemonomimi toddler`, 옷 `a cream-white baby smock dress with a small pink bow at the collar and tiny brown shoes`, 머리 `Short fluffy light-brown hair with rounded bangs`, 눈 `brown`, 표정 `a tiny worried open mouth`, 소품 `She hugs one big brown acorn against her chest with both arms`, 배경 light sky-blue. 귀가 머리색으로 나와 `tools/pup_tea.py`가 영웅 귀 색으로 바꾼다.

## 앱 아이콘 후보 (32×32, 2안씩 — 적용 안 함, `tools/appicon_src/`)
- A 얼굴: `A tiny app icon for a cozy idle game about a mouse-girl teahouse: the face of one super-deformed chibi anime girl seen from the front … chestnut-brown short bob hair with fluffy bangs, a small white frilled headband, huge round sparkling amber eyes … Only her head and ears, filling a round golden-yellow badge with a darker gold rim. … bold and readable at very small size. On a plain light sky-blue background.`
- B 찻주전자: `… one round cream-white porcelain teapot with a band of small blue painted flowers, a red knob on its lid, a short curved spout and a round handle, with two big round light-gray mouse ears with pink insides peeking up from behind the lid, a tiny round wooden door and one small window glowing warm yellow … On a plain light pink background, no ground, no shadow.`

## 영웅 소품 방향
생성본은 소품을 어느 손에 들지 고르기 어렵다. 적은 오른쪽이므로 왼손(화면 왼쪽)에 든 그림은 `heroes_tea.MIRRORED`에 넣어 뒤집는다(정면 그림이라 뒤집어도 어색하지 않다).

## 보스 크기 그림 (80×72, `tools/enemies_src/hd/`)
정예·보스·거대한 기질용. 적 프롬프트 그대로에 첫 문장 끝을 `…, side view facing left, the same character as the reference image drawn larger with finer detail.`로 바꾸고, **`reference_images`에 작은 그림(40×36 PNG의 base64) 한 장**을 넣는다(`rd_lite`는 참조 이미지 1장 지원). 참조가 있으면 색·무늬·소품이 거의 그대로 따라온다(1안으로 충분했다). 색 역할은 `enemies_gen._hd_roles()`가 작은 그림에서 물려받으므로 종별 설정이 따로 필요 없다.

## 띠의 나무(52×68)·덤불(36×22)
```
A cute [round apple tree], front view, side-scrolling game background prop. [설명]. Soft warm pastel color palette, thick
soft dark-brown outlines, simple flat two-tone cel shading, cute storybook look. The tree fills the canvas and stands
exactly on the bottom edge, never cropped. On a plain [배경색] background, no ground, no grass, no shadow.
```
나무: apple tree with red apples and white blossoms / cherry blossom tree with drifting petals / giant red toadstool with baby mushrooms and a fern / tall violet mushroom with a tiny hanging lantern / teal-gray iron standpipe with a brass valve wheel on a brick base / old iron street lamp post with a glowing lantern / ball-shaped topiary in a terracotta pot / topiary clipped into a sitting cat / short plump dark-teal fir with golden star ornaments / tall slender fir with a golden star on top. 덤불은 `A cute low … bush`로 같은 틀(36×22도 `rd_lite`로 잘 나왔다).

