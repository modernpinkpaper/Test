"""Shot plan for Day 2 (Dec 23): what is on screen for every line of dec23_lines.py. Same format as oct2_long_plan.py.
Camera targets are named parts of each screen: ("box", zoom, fy, fx). Everything on screen is a fake example.
"""

DAY = "DAY 2"
DATE_LABEL = "Wednesday, Dec 23 · from my computer logs"
TITLE_DATE = "Wednesday · Dec 23"
DAY_START, DAY_END = 8 * 60 + 10, 15 * 60 + 52
SECTION = {"hook": "", "morning": "GOOD MORNING", "assist": "AI ASSISTANTS", "robot": "REAL LIFE MOMENT", "ads": "AMAZON ADS", "report": "THE BIG REPORT",
           "inbox": "THE INBOX", "etsy": "ETSY", "claude": "INBOX CLEANUP", "bids": "BID SPREE", "team": "THE TEAM", "ai": "WAIT, WHAT?", "claimer": "ORDER CLAIMER",
           "memorial": "A HARD ONE", "auto": "MY AUTOMATION", "logger": "THE LOGGER", "printer": "THE PRINTER", "wrap": "WRAP-UP", "stats": "MY DAY IN NUMBERS",
           "tomorrow": "TOMORROW", "bye": ""}
APP_PREFIX = [("printq", "the printer queue"), ("teams", "Microsoft Teams"), ("interrupted", "File Explorer"), ("battle", "Gmail"), ("pitch", "Gmail"), ("backfill", "Gmail"),
              ("inbox", "Gmail"), ("gpt", "ChatGPT"), ("conn", "Claude settings"), ("google", "Google sign-in"), ("shop", "a toy store"), ("orders", "Seller Central"),
              ("keepa", "Keepa"), ("ads", "Amazon Ads"), ("report", "Google Sheets"), ("etsy", "Etsy Ads"), ("cl_", "my Claude chat"), ("gcloud", "Google Cloud"),
              ("claimer", "Google Sheets"), ("gem", "Seller Central + Gemini"), ("ids", "InDesign"), ("save", "File Explorer"), ("printdlg", "Print"),
              ("pizza", "dinner!"), ("tomorrow", "Notepad"), ("lunch", "lunch break")]
MONTAGE = ["teams0", "battle", "gpt_cal2", "shop3", "orders74", "ads1", "report_ms", "etsy2", "keepa_kids", "claimer", "gem1", "ext1", "ids5", "cl_logger2", "pizza1"]
MONTAGE2 = ["report_ms", "report_mp", "report_sh", "report_md", "report_pd", "report_pe", "report_dn", "report_ms", "report_mp", "report_sh"]
STATS = [("⏱", "6h 18m", "active on the computer"), ("🖱", "1,416", "clicks"), ("🌐", "12", "different websites"), ("💲", "9", "bids saved in 4 minutes"),
         ("📦", "74 → 42", "unshipped orders"), ("🖨", "1", "printer that hates me")]
STAT_WORDS = ["Six", "fourteen", "Twelve", "Nine", "Seventy", "printer"]
STAT_SEGS = [1, 1, 1, 1, 2, 2]

J = {}


def s(key, scr_name, clock, **st):
    J[key] = (scr_name, dict(st, clock=clock))
    return key


A = lambda t, *k: ("a", t, *k)  # noqa: E731
U = lambda t, *k: ("u", t, *k)  # noqa: E731
TEAM = [("Team member A", "", "#c4314b"), ("Team member B", "", "#8764b8"), ("Team member C", "", "#038387"), ("Team member D", "", "#ca5010")]

T_CAL = "can u add to my calendar, to email my supplier jan 5th in regards to the paper shipment. And also add to email the other supplier to confirm when we can ship"
T_KS = "ok i target that key phrase in my ads.. custom stationary, but i am not getting many sales from it."
T_WAIT = "Ok while we wait for that, can we continue working on the weekly report and figuring out the seasonal core phrases for all 39 markets?"


def teams_msgs(msgs, who=0):
    chats = [(n, p, c) for n, p, c in TEAM]
    chats = chats[who:] + chats[:who]
    return dict(chats=[(n, "", c) for n, _, c in chats], msgs=msgs)


def ads_rows(bids):
    kws = [("custom stationery set", "Keyword - broad"), ("personalized stationery for girls", "Keyword - phrase"), ("kids thank you cards", "Keyword - broad"),
           ("asin=\"B0SAMPLE01\"", "Product"), ("stationery for women", "Keyword - exact"), ("monogrammed gift for couples", "Keyword - broad")]
    return [(k, m, f"{3200 - i * 410:,}", str(41 - i * 5), f"${18.40 - i * 2.1:.2f}", f"${64 - i * 9:.2f}", b) for i, ((k, m), b) in enumerate(zip(kws, bids))]


def screen_jobs():
    J.clear()
    s("printq", "printq2", "2:40 PM")
    s("printq_hl", "printq2", "2:40 PM", hl=1)
    s("teams0", "teams_chat", "8:10 AM", **teams_msgs([("them", "good morning!! 👋", "", "7:59 AM"), ("them", "i'll start on the rush orders first", "m1", "8:01 AM"),
                                                       ("them", "okie dokie", "m2", "8:02 AM")]))
    s("interrupted", "interrupted", "8:15 AM")
    s("battle", "gmail_msg", "8:15 AM", subject="MPP Battle: 60.5% · podium 76.7% · 2x Competitor A 🔺", **{"from": "MPP Brand Battle (my script)"}, time="6:00 AM",
      html="<p><b>Daily points = 1000 / BSR</b></p><table style='border-collapse:collapse;font-size:15px;margin:12px 0'>"
           "<tr><td style='padding:6px 16px 6px 0'>Sample Paper Co</td><td><b>60.5%</b></td></tr><tr><td style='padding:6px 16px 6px 0'>Podium (top 3)</td><td>76.7%</td></tr>"
           "<tr><td style='padding:6px 16px 6px 0'>Competitor A</td><td style='color:#c5221f'>2x 🔺</td></tr></table><p style='color:#5f6368'>Sent automatically every morning.</p>")
    for i, k in enumerate((0.4, 1.0)):
        s(f"gpt_cal{i + 1}", "chatgpt", "8:18 AM", on=3, conv=[], typing=T_CAL[:int(len(T_CAL) * k)])
    s("gpt_cal3", "chatgpt", "8:21 AM", on=3, conv=[U(T_CAL, "q"), A("<p>Done! I added two reminders to your calendar:</p><p>📅 <b>Jan 5</b> — Email your supplier about the paper shipment<br>"
                                                                         "📅 <b>Jan 5</b> — Confirm the ship date with the other supplier</p>")])
    s("conn", "connectors", "8:22 AM", search="calendar", n=1)
    s("google", "connectors", "8:22 AM", google=1)
    s("conn2", "connectors", "8:23 AM", search="calendar", n=2)
    s("shop1", "shop", "8:24 AM", q="blinky bot", empty=1)
    s("shop2", "shop", "8:25 AM", q="just play robot")
    s("shop3", "shop", "8:25 AM", q="just play robot", stage="cart", cart="1")
    s("shop4", "shop", "8:26 AM", stage="thanks", cart="")
    s("orders74", "sc_orders", "8:26 AM", pending=5, unshipped=74)
    s("keepa", "keepa", "8:27 AM")
    s("ads1", "ads", "8:30 AM", rows=ads_rows(["0.80", "0.90", "0.75", "1.00", "0.85", "0.70"]), edit=0)
    s("ads2", "ads", "8:30 AM", rows=ads_rows(["0.75", "0.90", "0.75", "1.00", "0.85", "0.70"]), saved={0}, edit=2)
    s("ads3", "ads", "8:33 AM", rows=ads_rows(["0.75", "0.90", "1.00", "1.00", "0.85", "0.70"]), saved={0, 2}, title="Ad group: PS-SAMPLE-157")
    for key, tab in (("report_ms", "Monthly summary"), ("report_mp", "Market purchases"), ("report_sh", "MPP share"), ("report_md", "Monthly detail"), ("report_pd", "Phrase data"),
                     ("report_pe", "Phrase evidence"), ("report_dn", "Data notes")):
        s(key, "report", "9:02 AM", tab=tab)
    s("report_v3", "report", "2:51 PM", tab="MPP share v3", v=3)
    s("gpt_rep1", "chatgpt", "9:00 AM", on=0, conv=[A("<p>Here's the updated <b>MPP Core Markets Monthly Report</b>. Open Google Sheet ↗</p>")], typing="the report looks incorrect")
    s("gpt_rep2", "chatgpt", "9:09 AM", on=0, conv=[U("the report looks incorrect"),
      U("I also think i need two market purchases by month. ONE is the 3% for me and my competitor thing.. The other is the whole market", "q"),
      A("<p>Got it — two separate numbers per month:</p><p>1. <b>Whole market</b> purchases<br>2. <b>You + Competitor A</b> only</p><p>I'll split them into two columns.</p>")])
    s("pitch", "gmail_msg", "9:24 AM", subject="Saw your TikTok 👀", **{"from": "Creator Partnerships"}, av="#00897b", time="9:21 AM",
      html="<p>Hey,</p><p>We came across your TikTok and think you'd be a <b>great fit</b> for a paid collaboration this January...</p><p>Let us know!</p>")
    s("teams_ship", "teams_chat", "9:31 AM", **teams_msgs([("them", "a customer said her package never came, it's not amazon", "", "9:29 AM"),
      ("me", "i assume its not an amazon order? if im correct, just get the shipping info from her order and give her the new tracking. OR you can create the label", "ship", "9:31 AM")], 3))
    s("teams_etsy", "teams_chat", "9:40 AM", **teams_msgs([("them", "i'm still going through the etsy titles and tags sheet", "", "9:38 AM"),
      ("me", "i need this done, and executed today, with many skus already", "etsy", "9:40 AM")], 2))
    for i in range(6):
        s(f"etsy{i}", "etsy_ads", "10:01 AM", hl=i)
    s("cl_mail1", "claude", "10:06 AM", on=0, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks sync project"],
      conv=[A("<p>Your Amazon email rules are live. ✅ Shipping confirmations and ad reports now skip the inbox.</p><p><b>Left alone:</b> \"Order inquiry from Amazon customer\" emails are still in "
              "your inbox (50+), because those are real customers. Want me to add a rule that labels them instead?</p>", "ans")])
    s("cl_mail2", "claude", "10:07 AM", on=0, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks sync project"],
      conv=[A("<p><b>Left alone:</b> \"Order inquiry from Amazon customer\" emails (50+), because those are real customers. Want me to add a rule that labels them instead?</p>"),
            U("yes please add it.", "yes"), A("<p>Added. They'll get a <b>Customer</b> label and stay in the inbox.</p>")])
    s("inbox", "gmail", "10:08 AM", archived=2, count="37,210")
    s("keepa_kids", "keepa", "10:41 AM", filter="kids", prods=[("Competitor A Stationery Notepads for Kids", "3,201", "$18.99", ""),
      ("Competitor A Notepads for Parent, Gifts", "4,455", "$16.99", ""), ("Sample Shop Kids Giraffe Stationery", "5,010", "$19.99", ""),
      ("Competitor B Kids Thank You Cards", "5,874", "$14.99", ""), ("Sample Shop Unicorn Thank You Cards", "6,320", "$17.99", "")])
    bids = ["0.70", "0.80", "0.80", "0.95", "0.80", "0.60"]
    new = ["0.90", "0.90", "0.85", "0.90", "0.90", "0.45"]
    for k in range(7):
        cur = [new[i] if i < k else bids[i] for i in range(6)]
        s(f"bid{k}", "ads", "10:48 AM", title="Ad group: KS-SAMPLE-190", campaign="SP - Manual - KS Kids Stationery", search="personalized stationery for girls",
          rows=ads_rows(cur), saved=set(range(k)), edit=k if k < 6 else None)
    s("gpt_ks", "chatgpt", "11:00 AM", on=1, conv=[A("<p>Lemon Grace-style listings rank for <b>custom stationery</b> mostly through their main image and reviews...</p>")], typing=T_KS)
    s("teams_colL", "teams_chat", "11:06 AM", **teams_msgs([("them", "i marked the ones to skip in column L", "", "11:05 AM"),
      ("me", "im confused.. it says under column L, skip..", "colL", "11:06 AM")], 2))
    s("teams_wish", "teams_chat", "11:20 AM", **teams_msgs([("me", "hey, can you give me an update. i will be out tomorrow", "", "11:08 AM"),
      ("them", "sure! almost done with the list", "", "11:14 AM"), ("me", "ok and what is left on the wish list?", "", "11:16 AM"),
      ("me", "ok so 3 things left?", "", "11:20 AM"), ("me", "for kw library, i have a few thoughts.", "kw", "11:22 AM")], 1))
    s("lunch", "blank", "11:24 AM")
    s("cl_bot", "claude", "12:07 PM", on=1, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks sync project"],
      conv=[U("what are the amazon and etsy rules for bots? what am i allowed to automate?"),
            A("<p>Short version: tools that <b>help you</b> work faster are fine. Tools that pretend to be a person, scrape other sellers, or message buyers without you are not.</p>", "ans")])
    s("gcloud", "gcloud", "12:44 PM")
    s("cl_cloud1", "claude", "12:49 PM", on=3, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks two-account sync extension"],
      conv=[A("<p>Opening Google Cloud to create a project for the extension…</p>")], typing="hey.. can you tell me what you are doing here? i see a")
    s("cl_cloud2", "claude", "12:51 PM", on=3, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks two-account sync extension"],
      conv=[U("hey.. can you tell me what you are doing here? i see a new project"), A("<p>Sorry! That's for the <b>Google Tasks sync</b> you asked for. It needs its own Cloud project "
                                                                                        "so your two accounts can share tasks. I'll ask before opening things next time.</p>", "ans")])
    s("backfill", "gmail_msg", "12:50 PM", subject="[Task Update] MPP Keepa History Backfill", **{"from": "ChatGPT Tasks"}, av="#0d0d0d", time="12:41 PM",
      html="<p>Keepa historical data — <b>progress update 110 of 260 (42.3%)</b></p><div style='height:14px;width:520px;background:#eee;border-radius:7px;overflow:hidden'>"
           "<div style='height:14px;width:42%;background:#10a37f'></div></div><p style='color:#5f6368'>Next batch runs in 1 hour.</p>")
    s("gpt_wait", "chatgpt", "12:53 PM", on=0, conv=[U(T_WAIT, "q"), A("<p>Yes! Let's do the seasonal core phrases. Starting with the first 10 of your 39 markets…</p>")])
    s("claimer", "claimer", "12:59 PM")
    s("claimer2", "claimer", "1:16 PM", note2="FROM DALIA: your shopify orders did not log into your total for some reason, so I fixed it ✓")
    s("teams_mem", "teams_chat", "1:18 PM", **teams_msgs([("them", "this memorial order, i can't tell what she wants in the personalized section", "", "1:17 PM"),
      ("me", "is it a prayer?", "", "1:17 PM"), ("me", "ok.. so i think she trying to thank people", "mem", "1:23 PM"), ("me", "or...", "", "1:23 PM")], 2))
    s("gem0", "gemini", "1:19 PM")
    s("gem1", "gemini", "1:22 PM", conv=[("u", "i cant contact her.. so what do u suggest i put in the personalized section?"),
      ("a", "You could keep her words and gently correct the grammar, so it still sounds like her."), ("u", "SO do people say a novena about the person who passed?"),
      ("a", "Yes, many Catholic families pray a novena for a loved one who passed."), ("u", "would it be ok to add her words (the grammatically correct version) to what we already wrote?")])
    s("ext1", "sc_orders", "1:44 PM", pending=7, unshipped=58, ext=1)
    s("ext2", "sc_orders", "1:44 PM", pending=7, unshipped=58, ext=1, saved=1)
    for k in range(6):
        s(f"ids{k}", "id_scripts", "2:25 PM", hl=1, files=k)
    s("cl_logger1", "claude", "2:00 PM", on=2, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks sync project"],
      conv=[U("hi, can you look at the mt logs today and look at the indesign logger and tell me if someone edited a text box, like typed into it, or deleted a character", "q")])
    s("cl_logger2", "claude", "3:25 PM", on=2, chats=["Amazon email auto-archive rules", "Amazon and Etsy bot policies", "Mt logs", "Google Tasks sync project"],
      conv=[U("…tell me if someone edited a text box, like typed into it, or deleted a character"),
            A("<p>Right now the logger only records that a text frame <b>changed</b>, not what changed.</p><p>The one way to get exact answers is to have the logger <b>save the text before "
              "and after each edit</b>. Here's an updated <code>mpp-indesign-logger.jsx</code> that does that. ⬇ Download file</p>", "ans")])
    s("save1", "startup_save", "3:48 PM", dialog=1)
    s("save2", "startup_save", "3:49 PM", saved=1)
    s("printdlg", "gdoc", "2:40 PM", title="MPP 2027 Team Plan Workbook", print=1, printer="Brother Laser",
      content="<div style='font:700 22px Arial;margin-bottom:10px'>2027 Team Plan</div><p>Roles · Goals · Schedule</p><p>(details left out on purpose)</p>")
    s("orders42", "sc_orders", "3:31 PM", pending=6, unshipped=42)
    s("pizza0", "pizza", "3:34 PM")
    s("pizza1", "pizza", "3:35 PM", added=1)
    s("tomorrow", "notepad", "3:52 PM", tabs=["after christmas.txt"], text=["AFTER CHRISTMAS", "", "☐ unpause the printer (again)", "☐ market report — version 4",
      "☐ check the new InDesign logger on every computer", "☐ reply to the TikTok email?", "☐ Keepa backfill: 260 of 260"])
    return [(k, n, st) for k, (n, st) in J.items()]


def sh(scr, clock=None, cam=None, cur=None, clicks=None, keys=None, sfx=None, face=None, fx=None):
    return dict(scr=scr, clock=clock, cam=cam or [(0, "full")], cur=cur or [], clicks=clicks or [], keys=keys or [], sfx=sfx or [], face=face, fx=fx)


SHOTS = [
    # hook
    sh("printq_hl", "2:40", cam=[(0, ("queue", 1.3, 0.15)), ("paused", ("queue_title", 2.6))], sfx=[(0.02, "error")], face="annoyed"),
    sh("printq_hl", "2:40", cam=[(0, ("job0", 2.2)), ("personal", ("queue_title", 2.8))], sfx=[("paused", "error")], face="eye_roll"),
    sh("printq", "2:40", fx="title", face="excited"),
    # morning
    sh("teams0", "8:10", cam=[(0, ("msgs", 1.3, 1)), ("messaged", ("m1", 2.2))], sfx=[(0.1, "notif"), (0.3, "notif")]),
    sh("interrupted", "8:15", cam=[(0, ("dlg", 1.8)), ("Cancel", ("close", 2.4))], cur=[(0, (900, 900)), ("Cancel", "close")], clicks=["Great."], face="annoyed"),
    sh("battle", "8:15", cam=[(0, ("subject", 1.8, 0.5, 0.3)), ("competitor", ("body", 1.8, 0.3, 0.2))], sfx=[(0.05, "notif")], face="excited"),
    sh("battle", "8:15", cam=[(0, ("body", 2.2, 0.35, 0.2)), ("archived", ("archive", 2.6))], cur=[("archived", "archive")], clicks=["archived"], face="smug"),
    # assist
    sh([(0, "gpt_cal1"), (0.45, "gpt_cal2"), (0.92, "gpt_cal3")], "8:18", cam=[(0, ("prompt", 1.9)), (0.92, ("last", 1.7))], keys=[(0.05, 0.9)], sfx=[(0.92, "send")]),
    sh([(0, "conn"), ("Sign", "google"), ("add", "conn2"), ("again", "google")], "8:22", cam=[(0, ("list", 1.6)), ("Sign", ("card", 1.4)), ("add", ("addacct", 2.2)), ("again", ("card", 1.4))],
       cur=[(0, "cal"), ("Sign", "continue"), ("add", "addacct"), ("again", "continue")], clicks=["Sign", "check,", "add", "again."]),
    sh("google", "8:23", cam=[(0, ("card", 1.6)), ("never", ("card", 2.0, 0.3, 0.3))], face="eye_roll"),
    # robot
    sh("shop1", "8:24", cam=[(0, ("search", 1.8))], keys=[(0.2, 0.5)], face="excited"),
    sh([(0, "shop2"), ("Add", "shop3"), ("Done.", "shop4")], "8:25", cam=[(0, ("robot", 1.7)), ("Add", ("checkout", 1.8)), ("Done.", ("thanks", 1.6))],
       cur=[(0, "robot"), ("Add", "checkout")], clicks=["Add", "Checkout."], keys=[(0, 0.15)], sfx=[("Done.", "success")], face="excited"),
    sh("shop4", "8:26", cam=[(0, ("thanks", 2.0))], face="smug"),
    # ads
    sh("orders74", "8:26", cam=[(0, ("unshipped", 2.2)), ("number", ("unshipped", 2.8))], sfx=[(0.05, "whoosh")]),
    sh("keepa", "8:27", cam=[(0, ("grid", 1.5, 0.3, 0.4))], cur=[(0, "p0")], clicks=[0.4]),
    sh([(0, "ads1"), ("seventy", "ads2"), ("dollar.", "ads3")], "8:30", cam=[(0, ("bid0", 2.2)), ("seventy", ("bid2", 2.2)), ("Next", ("grid", 1.5, 0.3, 0.6))],
       cur=[(0, "bid0"), ("seventy", "bid2")], clicks=["eighty", "seventy", "dollar."], keys=[("eighty", "seventy")]),
    sh("ads3", "8:33", cam=[(0, ("grid", 1.4, 0.35, 0.65))], face="smug"),
    # report
    sh([(0, "report_ms"), ("purchases,", "report_mp"), ("share,", "report_sh"), ("phrase", "report_pd"), ("evidence,", "report_pe")], "8:59",
       cam=[(0, ("grid", 1.35, 0.15, 0.4)), ("tabs.", ("tabs", 1.6, 0.5, 0.45))], cur=[(0, "tabs")], clicks=["purchases,", "share,", "phrase", "evidence,"]),
    sh("gpt_rep1", "9:00", cam=[(0, ("prompt", 2.0))], keys=[(0.3, 0.85)], sfx=[(0.88, "send")], face="annoyed"),
    sh([(0, "gpt_rep2"), ("kept", "report_sh")], "9:09", cam=[(0, ("q", 1.9)), ("kept", ("grid", 1.6, 0.12, 0.45))]),
    sh("report_ms", ("9:02", "9:09"), fx="montage2", face="neutral"),
    sh("report_v3", "2:51", cam=[(0, ("tabs", 1.7, 0.5, 0.75))], face="smug"),
    # inbox
    sh("pitch", "9:24", cam=[(0, ("subject", 2.0, 0.5, 0.25)), ("fit", ("body", 2.0, 0.2, 0.3))], sfx=[(0.03, "notif")], face="excited"),
    sh("pitch", "9:24", cam=[(0, ("body", 2.4, 0.25, 0.3))], face="smug"),
    sh("teams_ship", "9:31", cam=[(0, ("ship", 1.9))], keys=[(0, 0.6)], sfx=[(0.62, "send")]),
    # etsy
    sh("teams_etsy", "9:40", cam=[(0, ("etsy", 2.1))], keys=[(0.4, 0.8)], sfx=[(0.82, "send")], face="annoyed"),
    sh([(0, "etsy0"), ("Bernese", "etsy1"), ("Unicorn", "etsy3"), ("patriotic", "etsy4"), ("boxer", "etsy5")], "10:01", cam=[(0, ("grid", 1.5, 0.25, 0.4)), ("patriotic", ("grid", 1.5, 0.7, 0.4))],
       cur=[(0, "e0"), ("Bernese", "e1"), ("Unicorn", "e3"), ("patriotic", "e4"), ("boxer", "e5")], clicks=["giraffe", "Bernese", "Unicorn", "patriotic", "boxer"]),
    sh("etsy0", "10:00", cam=[(0, ("create", 2.4)), ("giraffes.", ("e0", 2.0))], cur=[(0, "create")], clicks=["new"], sfx=[("giraffes.", "ding")], face="excited"),
    # claude email cleanup
    sh("cl_mail1", "10:06", cam=[(0, ("ans", 1.7))]),
    sh("cl_mail2", "10:07", cam=[(0, ("yes", 2.2))], keys=[(0.55, 0.75)], sfx=[(0.78, "send")]),
    sh("inbox", "10:08", cam=[(0, ("inbox", 1.6, 0.05, 0.2))], face="smug"),
    # bids
    sh("keepa_kids", "10:41", cam=[(0, ("filter", 2.2)), ("campaigns.", ("grid", 1.5, 0.3, 0.4))], keys=[(0.15, 0.3)]),
    sh([(0, "bid0"), ("Ninety", "bid1"), ("Eighty", "bid3"), ("Forty", "bid5"), (0.95, "bid6")], "10:48", cam=[(0, ("grid", 1.5, 0.35, 0.7))],
       cur=[(0, "bid0"), ("Ninety", "save1"), ("Eighty", "save3"), ("Forty", "save5")], clicks=["Save.", "Ninety.", "Eighty", "Forty", 0.97], sfx=[(0.98, "success")], face="excited"),
    sh("bid6", "10:51", cam=[(0, ("grid", 1.4, 0.4, 0.7))], face="smug"),
    sh("gpt_ks", "11:00", cam=[(0, ("prompt", 1.9))], keys=[(0.1, 0.55)]),
    # team
    sh("teams_colL", "11:06", cam=[(0, ("colL", 2.2))], keys=[(0.3, 0.6)], sfx=[(0.62, "send")], face="surprised"),
    sh("teams_wish", "11:20", cam=[(0, ("msgs", 1.5, 0.6)), ("library.", ("kw", 2.2))]),
    sh("lunch", ("11:24", "12:01"), fx="clockpunch", face="happy"),
    # ai
    sh("cl_bot", "12:07", cam=[(0, ("ans", 1.8))]),
    sh("gcloud", "12:44", cam=[(0, "full"), ("New", ("proj", 2.2))], face="surprised", sfx=[("look", "error")]),
    sh([(0, "cl_cloud1"), ("Turns", "cl_cloud2")], "12:49", cam=[(0, ("prompt", 2.0)), ("Turns", ("ans", 1.8))], keys=[(0.02, 0.3)], face="smug"),
    sh([(0, "backfill"), ("So", "gpt_wait")], "12:50", cam=[(0, ("body", 1.9, 0.3, 0.3)), ("So", ("q", 1.9))], sfx=[(0.02, "notif")]),
    # claimer
    sh("claimer", "12:59", cam=[(0, ("grid", 1.5, 0.15, 0.35))]),
    sh("claimer", "1:10", cam=[(0, ("shop", 2.6))], face="annoyed"),
    sh([(0, "claimer"), ("note", "claimer2")], "1:16", cam=[(0, ("note", 1.8)), ("note", ("note", 2.2))], cur=[(0, "note")], clicks=[0.4], keys=[("note", 0.95)]),
    # memorial
    sh("gem0", "1:17", cam=[(0, ("cust", 1.8))], face="sad"),
    sh("teams_mem", "1:23", cam=[(0, ("mem", 1.9))], face="sad"),
    sh("gem1", "1:22", cam=[(0, ("panel", 1.6, 0.7))], face="sad"),
    # automation
    sh([(0, "ext1"), ("download", "ext2")], "1:44", cam=[(0, ("ext", 2.0)), ("download", ("toast", 2.2))], cur=[(0, (500, 700)), ("button.", "scrape")], clicks=["Scrape"],
       sfx=[("download", "ding")], face="excited"),
    sh([(0, "ids0"), ("files.", "ids1"), ("card,", "ids2"), ("envelope,", "ids3"), ("Boom,", "ids4"), (0.9, "ids5")], "2:25",
       cam=[(0, ("create", 2.4)), ("files.", ("files", 2.2, 0.2))], cur=[(0, "create")], clicks=["files."], sfx=[("Boom,", "pop"), ("boom,", "pop"), (0.9, "pop")], face="excited"),
    sh("ids5", "2:26", cam=[(0, ("files", 2.0, 0.3))], fx="confetti", face="happy", sfx=[(0.05, "tada")]),
    # logger
    sh("cl_logger1", "2:00", cam=[(0, ("q", 1.9))]),
    sh("cl_logger2", "3:25", cam=[(0, ("ans", 1.8))]),
    sh([(0, "save1"), ("Restarted", "save2")], "3:48", cam=[(0, ("saveas", 1.6)), ("Restarted", ("f0", 2.2))], cur=[(0, "save")], clicks=["saved", "Three", "Just"], face="excited"),
    # printer
    sh("printdlg", "2:40", cam=[(0, "full"), ("print.", ("printbtn", 1.8))], cur=[(0, "printbtn")], clicks=["print."], sfx=[(0.95, "print")]),
    sh("printq_hl", "2:40", cam=[(0, ("queue_title", 2.8)), ("printer", ("job0", 2.2))], sfx=[(0.05, "error")], face="eye_roll"),
    # wrap
    sh("orders42", "3:31", cam=[(0, ("unshipped", 2.6)), ("crushed", ("unshipped", 3.0))], sfx=[(0.6, "success")], face="excited"),
    sh([(0, "pizza0"), ("Add", "pizza1")], "3:33", cam=[(0, ("marg", 1.7)), ("Twenty", ("cart", 2.4))], cur=[(0, "add")], clicks=["Add"], face="happy"),
    sh("orders42", ("3:38", "3:52"), fx="logoff"),
    # stats + tomorrow + bye
    sh("orders42", "3:52", fx="stats", face="excited"),
    sh("orders42", "3:52", fx="stats", face="neutral"),
    sh("orders42", "3:52", fx="stats", face="happy"),
    sh("tomorrow", "3:52", cam=[(0, ("text", 1.9, 0.15, 0.35))], keys=[(0, 0.9)]),
    sh("tomorrow", "3:52", fx="end", face="smug"),
    sh("tomorrow", "3:52", fx="end", face="happy"),
]
