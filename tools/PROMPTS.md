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
