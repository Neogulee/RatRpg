// A fake user32/shell32/dwmapi/... for tools/win32fake: one game window, one foreground window, one monitor, all plain
// state that Program.cs reads and writes. Built as one library that answers for every DLL name the game imports.
// It mimics only what the window code relies on; it is no proof of how Windows itself behaves.
#include <stdint.h>
#include <string.h>
#include <unistd.h>

typedef struct { int32_t l, t, r, b; } Rect;
typedef struct { int32_t x, y; } Point;
typedef struct { int32_t size; Rect monitor, work; uint32_t flags; } MonitorInfo;

enum { GAME = 100, OTHER = 200, MONITOR = 1 };
struct State {
    Rect game, other, monitor, work;
    int32_t gameStyle, gameEx, otherStyle, otherEx;
    int32_t gameZ, otherZ;          // higher = in front (within its band: topmost windows are above the others)
    int32_t foreground;             // GAME or OTHER
    int32_t iconic;                 // the game is minimized
    int32_t cursorX, cursorY, keyLeft, keyAlt;
    int32_t shellState;             // SHQueryUserNotificationState's answer (5 = accepts notifications)
    int32_t autoHide;               // an auto-hidden taskbar at the bottom
    volatile int32_t shellHeld;     // Explorer hangs: nobody gets an answer until this is 0 again
    int32_t nMove, nAppBar, nShellState, nStyle; // calls so far
    int32_t mainThreadShellCalls;   // shell calls from the thread that called fake_state
    uint16_t otherClass[64];
};
static struct State s;
static __thread int isMain;
struct State *fake_state(void) { isMain = 1; return &s; }

static void explorer(int32_t *calls)
{
    __sync_fetch_and_add(calls, 1);
    if (isMain) { s.mainThreadShellCalls++; return; } // counted as a failure; waiting too would hang the check itself
    while (s.shellHeld) usleep(1000);
}
static int width(Rect r) { return r.r - r.l; }
static int height(Rect r) { return r.b - r.t; }
static void front(intptr_t h) { if (h == GAME) s.gameZ = s.otherZ + 1; else s.otherZ = s.gameZ + 1; }

intptr_t GetActiveWindow(void) { return s.foreground == GAME ? GAME : 0; }
intptr_t GetForegroundWindow(void) { return s.foreground; }
intptr_t FindWindowExW(intptr_t p, intptr_t after, void *c, void *t) { return after == 0 ? GAME : 0; }
uint32_t GetCurrentProcessId(void) { return 7; }
uint32_t GetWindowThreadProcessId(intptr_t h, uint32_t *pid) { *pid = h == GAME ? 7 : 8; return 1; }
int IsWindow(intptr_t h) { return h == GAME || h == OTHER; }
int IsIconic(intptr_t h) { return h == GAME && s.iconic; }
int IsZoomed(intptr_t h) { return 0; }
int GetWindowRect(intptr_t h, Rect *r)
{
    Rect away = { -32000, -32000, -31840, -31972 };
    *r = h != GAME ? s.other : s.iconic ? away : s.game;
    return 1;
}
int GetClientRect(intptr_t h, Rect *r) { r->l = r->t = 0; r->r = width(s.game); r->b = height(s.game); return 1; } // frameless
int ClientToScreen(intptr_t h, Point *p) { p->x += s.game.l; p->y += s.game.t; return 1; }
int ScreenToClient(intptr_t h, Point *p) { p->x -= s.game.l; p->y -= s.game.t; return 1; }
int AdjustWindowRectEx(Rect *r, uint32_t style, int menu, uint32_t ex) { return 1; }
int SetWindowPos(intptr_t h, intptr_t after, int x, int y, int cx, int cy, uint32_t f)
{
    if (h != GAME) return 0;
    if (!(f & 0x4)) // not SWP_NOZORDER
    {
        if (after == -1) { s.gameEx |= 8; front(GAME); }
        else if (after == -2) { s.gameEx &= ~8; front(GAME); }       // "above all non-topmost windows"
        else if (after == OTHER) s.gameZ = s.otherZ - 1;
    }
    if (s.iconic) return 1;
    int w = width(s.game), ht = height(s.game);
    if (!(f & 0x2)) { s.nMove++; s.game.l = x; s.game.t = y; }
    if (!(f & 0x1)) { w = cx; ht = cy; }
    s.game.r = s.game.l + w; s.game.b = s.game.t + ht;
    return 1;
}
int ShowWindow(intptr_t h, int cmd) { if (cmd == 6) s.iconic = 1; return 1; }
intptr_t GetWindowLongPtrW(intptr_t h, int i) { return (uint32_t)(h == GAME ? (i == -16 ? s.gameStyle : s.gameEx) : (i == -16 ? s.otherStyle : s.otherEx)); }
intptr_t SetWindowLongPtrW(intptr_t h, int i, intptr_t v) { if (h == GAME) { s.nStyle++; if (i == -16) s.gameStyle = (int32_t)v; else s.gameEx = (int32_t)v; } return 1; }
int GetClassNameW(intptr_t h, uint16_t *name, int max)
{
    int n = 0;
    if (h == OTHER) for (; n < max - 1 && s.otherClass[n]; n++) name[n] = s.otherClass[n];
    name[n] = 0;
    return n;
}
intptr_t MonitorFromRect(Rect *r, uint32_t f) { return MONITOR; }
intptr_t MonitorFromPoint(Point p, uint32_t f)
{
    return f == 2 || (p.x >= s.monitor.l && p.x < s.monitor.r && p.y >= s.monitor.t && p.y < s.monitor.b) ? MONITOR : 0;
}
int GetMonitorInfo(intptr_t m, MonitorInfo *i) { i->monitor = s.monitor; i->work = s.work; i->flags = 1; return 1; }
int GetCursorPos(Point *p) { p->x = s.cursorX; p->y = s.cursorY; return 1; }
int16_t GetAsyncKeyState(int k) { return (int16_t)((k == 1 && s.keyLeft) || (k == 0x12 && s.keyAlt) ? 0x8000 : 0); }
int GetSystemMetrics(int i) { return 0; }
int SetLayeredWindowAttributes(intptr_t h, uint32_t c, uint8_t a, uint32_t f) { return 1; }
int DwmExtendFrameIntoClientArea(intptr_t h, void *m) { return 0; }
int SetWindowDisplayAffinity(intptr_t h, uint32_t a) { return 1; }
int FlashWindowEx(void *i) { return 1; }
void DisableProcessWindowsGhosting(void) { }
int RtlGetVersion(uint32_t *v) { v[1] = 10; v[2] = 0; v[3] = 22631; return 0; }

intptr_t SHAppBarMessage(uint32_t msg, uint8_t *d)
{
    explorer(&s.nAppBar);
    return s.autoHide && *(uint32_t *)(d + 20) == 3 ? 1 : 0; // APPBARDATA.uEdge at 20 on x64; 3 = bottom
}
int SHQueryUserNotificationState(int *state)
{
    explorer(&s.nShellState);
    *state = s.shellState;
    return 0;
}

int RegSetKeyValueW(intptr_t k, void *a, void *b, uint32_t t, void *d, uint32_t n) { return 0; }
int RegDeleteKeyValueW(intptr_t k, void *a, void *b) { return 0; }
int RegGetValueW(intptr_t k, void *a, void *b, uint32_t f, void *t, void *d, void *n) { return 2; }
uint32_t GetModuleFileNameW(intptr_t m, uint16_t *n, uint32_t z) { n[0] = 'g'; n[1] = 0; return 1; }
