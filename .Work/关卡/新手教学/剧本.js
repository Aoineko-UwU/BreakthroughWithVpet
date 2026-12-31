// 本地双击打开分镜可直接读取。下方对象也可在分镜页中编辑、导出为 JSON。
// holdSeconds 为 0 时等玩家点按，否则从打字结束后开始计时。id 绑定演出，请勿改名。
const tutorialScript = {
  "speaker": "神秘猫",
  "charactersPerSecond": 16,
  "lines": [
    {
      "id": "hello",
      "expression": "normal",
      "text": "看样子你需要点帮助不是吗喵？",
      "focus": "pet",
      "holdSeconds": 0
    },
    {
      "id": "restless",
      "expression": "wry",
      "text": "简单来说，你的凑女鹅在你的电脑桌面闲不住了！",
      "focus": "pet",
      "holdSeconds": 0
    },
    {
      "id": "escape",
      "expression": "joy",
      "text": "趁你不注意她偷溜出门辣！",
      "focus": "pet",
      "holdSeconds": 0
    },
    {
      "id": "responsibility",
      "expression": "wry",
      "text": "作为她的主人你该起到监管义务！（）",
      "focus": "pet",
      "holdSeconds": 0
    },
    {
      "id": "toolbar",
      "expression": "normal",
      "text": "这是你的道具栏喵",
      "focus": "toolbar",
      "holdSeconds": 0
    },
    {
      "id": "supply",
      "expression": "normal",
      "text": "每过一小会，都会随机生成一个道具",
      "focus": "toolbar",
      "holdSeconds": 0
    },
    {
      "id": "protect",
      "expression": "joy",
      "text": "善加利用，保护好你的凑女鹅喵！",
      "focus": "toolbar",
      "holdSeconds": 0
    },
    {
      "id": "catalog",
      "expression": "normal",
      "text": "图鉴里整理好了道具的作用，不清楚的话可以去看一眼喵",
      "focus": "catalog",
      "holdSeconds": 0
    },
    {
      "id": "zoom",
      "expression": "normal",
      "text": "可以通过缩放条，调整你的视野范围喵",
      "focus": "zoom",
      "holdSeconds": 0
    },
    {
      "id": "watch",
      "expression": "normal",
      "text": "总之你的任务就是看好这个小家伙....",
      "focus": "pet",
      "holdSeconds": 0
    },
    {
      "id": "ranAway",
      "expression": "shock",
      "text": "喂！别走神了喵！你的凑女鹅跑了！",
      "focus": "chase",
      "holdSeconds": 1.5
    },
    {
      "id": "catchUp",
      "expression": "normal",
      "text": "总之快跟上吧，看看有没有什么能帮上忙的喵",
      "focus": "chase",
      "holdSeconds": 1.5
    },
    {
      "id": "stuck",
      "expression": "wry",
      "text": "这萝莉丝扎啤吧喵....",
      "focus": "wall",
      "holdSeconds": 1.5
    },
    {
      "id": "help",
      "expression": "normal",
      "text": "好了别光看着辣，用道具帮帮她吧",
      "focus": "wall",
      "holdSeconds": 1.5
    },
    {
      "id": "nice",
      "expression": "joy",
      "text": "干得不错喵！",
      "focus": "ramp",
      "holdSeconds": 1.5
    },
    {
      "id": "allDone",
      "expression": "joy",
      "text": "好啦我已经没什么可以教你的了喵！",
      "focus": "ramp",
      "holdSeconds": 1.5
    },
    {
      "id": "sleep",
      "expression": "sleep",
      "text": "我要去睡觉啦喵！",
      "focus": "ramp",
      "holdSeconds": 1.5
    },
    {
      "id": "shock",
      "expression": "shock",
      "text": "o.O?",
      "focus": "storm",
      "holdSeconds": 1.5
    },
    {
      "id": "laugh",
      "expression": "wry",
      "text": "气笑了喵",
      "focus": "storm",
      "holdSeconds": 1.5
    },
    {
      "id": "apple",
      "expression": "normal",
      "text": "没办法，这个给你吧喵",
      "focus": "storm",
      "holdSeconds": 1.5
    },
    {
      "id": "careful",
      "expression": "wry",
      "text": "真是不能大意呢喵...",
      "focus": "recovery",
      "holdSeconds": 1.5
    },
    {
      "id": "gift",
      "expression": "joy",
      "text": "哦对了，这个你带上吧喵，可能会对你有点用喵",
      "focus": "recovery",
      "holdSeconds": 1.5
    },
    {
      "id": "farewell",
      "expression": "joy",
      "text": "本喵只能帮你到这了喵，跟紧你的凑女鹅！",
      "focus": "bag",
      "holdSeconds": 1.5
    }
  ],
  "hints": [
    {
      "id": "continue",
      "desktop": "点击任意位置继续",
      "mobile": "轻触任意位置继续"
    },
    {
      "id": "selectLog",
      "desktop": "点击道具栏里的木头",
      "mobile": "点选道具栏里的木头"
    },
    {
      "id": "rotateLog",
      "desktop": "滚轮向上转一格，让右端翘起",
      "mobile": "点一次「旋转」，让右端翘起"
    },
    {
      "id": "placeLog",
      "desktop": "把木头移到虚线上，左键放下",
      "mobile": "把木头拖到虚线上松手，也可以点虚线放下"
    },
    {
      "id": "selectApple",
      "desktop": "点击金苹果",
      "mobile": "点选金苹果"
    },
    {
      "id": "placeApple",
      "desktop": "把金苹果移到萝莉丝头顶的光圈，左键放下",
      "mobile": "把金苹果拖到头顶的光圈松手，也可以点光圈放下"
    },
    {
      "id": "storeBomb",
      "desktop": "把炸弹从道具栏拖进小背包",
      "mobile": "按住炸弹，拖进小背包再松手"
    },
    {
      "id": "bag",
      "desktop": "小背包",
      "mobile": "小背包"
    },
    {
      "id": "reward",
      "desktop": "获得饰品",
      "mobile": "获得饰品"
    },
    {
      "id": "finish",
      "desktop": "教学完成",
      "mobile": "教学完成"
    },
    {
      "id": "back",
      "desktop": "返回营地",
      "mobile": "返回营地"
    },
    {
      "id": "invalid",
      "desktop": "靠近发光的位置再松开",
      "mobile": "靠近发光的位置再松开"
    },
    {
      "id": "noRoom",
      "desktop": "这里放不下了",
      "mobile": "这里放不下了"
    },
    {
      "id": "rotate",
      "desktop": "旋转",
      "mobile": "旋转"
    },
    {
      "id": "cancel",
      "desktop": "取消",
      "mobile": "取消"
    },
    {
      "id": "stored",
      "desktop": "已存入小背包",
      "mobile": "已存入小背包"
    },
    {
      "id": "bagHint",
      "desktop": "小背包只有一格，离开教学后归还",
      "mobile": "小背包只有一格，离开教学后归还"
    },
    {
      "id": "openBag",
      "desktop": "拖进背包存放，选中后可直接使用",
      "mobile": "拖进背包存放，选中后可直接使用"
    },
    {
      "id": "full",
      "desktop": "两边都满了，物品留在地上",
      "mobile": "两边都满了，物品留在地上"
    },
    {
      "id": "ask",
      "desktop": "是否进行新手教学？",
      "mobile": "是否进行新手教学？"
    },
    {
      "id": "start",
      "desktop": "开始教学",
      "mobile": "开始教学"
    },
    {
      "id": "skip",
      "desktop": "直接冒险",
      "mobile": "直接冒险"
    }
  ]
};
