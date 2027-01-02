"""App screens for Day 2 (Dec 23) of the vlog, built on the Day 1 kit in oct2_screens.py (same size, fonts, boxes).

    OCT2_FONTS=... python chibi/dec23_screens.py OUT_DIR [key ...]

Every name, order, amount and listing here is a fake example; layouts follow the real apps.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import oct2_screens as O                                      # noqa: E402
from oct2_screens import E, SC_CSS, chrome, desk, explorer, sc_page, screen, sheets_frame, toast, window   # noqa: E402,F401

S = O.S
O.TASK_DATE = "12/23/2026"


# ------------------------------------------------------------------ windows bits
@screen
def interrupted(st):
    body = explorer(["Downloads"], [("AMAZON ERROR CHECKER bookmarks", "12/22/2026 6:40 PM", "File folder", ""),
                                    ("112-5550193-7781024_label.pdf", "12/22/2026 5:12 PM", "PDF File", "88 KB")])
    w = window("Downloads - File Explorer", body, 40, 60, 1200, 1000, "explorer")
    dlg = ('<div style="padding:22px;font-size:14px;background:#f9f9f9;height:100%"><b style="font-size:17px">2 Interrupted Actions</b>'
           '<div style="margin:14px 0 8px;color:#333">This will cancel all transfers in progress.</div>'
           '<div style="border:1px solid #ddd;background:#fff;padding:10px;font-size:13px;line-height:1.8">📄 Copying 2 items to My Drive<br>⏸ Paused at 41%</div>'
           '<div style="margin-top:22px;display:flex;gap:8px;justify-content:flex-end"><span class="btn pri" data-t="close">Close</span><span class="btn">Skip</span></div></div>')
    if st.get("dialog", 1):
        w += window("2 Interrupted Actions", dlg, 300, 360, 680, 330, "explorer", tid="dlg")
    return desk(st["clock"], w, on=("explorer",))


@screen
def printq2(st):
    doc = "MPP 2027 Team Plan Workbook.pdf"
    rows = f'<tr data-t="job0"><td style="padding:7px 10px">📄 {doc}</td><td>Paused - Spooling - Degraded</td><td>Dalia</td><td>0</td><td>2:40 PM</td></tr>'
    title = "Brother Laser - Paused"
    body = (f'<div style="height:100%;display:flex;flex-direction:column;font-size:12px"><div style="display:flex;gap:18px;padding:6px 10px;border-bottom:1px solid #e5e5e5">'
            f'<span>Printer</span><span>Document</span><span>View</span></div><table style="width:100%;border-collapse:collapse"><tr style="text-align:left">'
            f'<th style="padding:6px 10px;font-weight:400;border-bottom:1px solid #ddd;width:46%">Document Name</th><th style="font-weight:400;border-bottom:1px solid #ddd">Status</th>'
            f'<th style="font-weight:400;border-bottom:1px solid #ddd">Owner</th><th style="font-weight:400;border-bottom:1px solid #ddd">Pages</th>'
            f'<th style="font-weight:400;border-bottom:1px solid #ddd">Submitted</th></tr>{rows}</table>'
            f'<div style="margin-top:auto;border-top:1px solid #e5e5e5;padding:5px 10px;color:#555">1 document(s) in queue</div></div>')
    w = window(title, body, 40, 60, 1200, 1000, "settings", tid="queue")
    if st.get("hl"):
        w = w.replace(f'>{title}</span>', f'><span class="hl" style="padding:2px 6px">{title}</span></span>')
    return desk(st["clock"], w, on=("settings",))


# ------------------------------------------------------------------ gmail message view
GM_MSG_CSS = """
.gmm{height:100%;display:flex;flex-direction:column;font-family:Roboto;background:#f6f8fc}
.gmm .top{height:64px;display:flex;align-items:center;gap:16px;padding:0 16px}
.gmm .s{flex:1;max-width:720px;height:48px;border-radius:24px;background:#eaf1fb;display:flex;align-items:center;padding:0 18px;color:#444;font-size:16px}
.gmm .box{flex:1;background:#fff;border-radius:16px;margin:0 16px 16px 16px;padding:20px 40px;overflow:hidden}
"""


@screen
def gmail_msg(st):
    body = (f'<style>{GM_MSG_CSS}</style><div class="gmm"><div class="top"><span style="font-size:20px">☰</span><b style="font:400 22px Roboto;color:#444">'
            f'<span style="color:#ea4335">M</span> Gmail</b><div class="s">🔍&nbsp; Search mail</div></div><div class="box">'
            f'<div style="display:flex;gap:22px;color:#444;font-size:16px;margin-bottom:18px">← <span data-t="archive">🗃</span> ⚠ 🗑 ✉ ⏱</div>'
            f'<div style="font-size:22px;color:#1f1f1f" data-t="subject">{E(st["subject"])}</div>'
            f'<div style="display:flex;align-items:center;gap:12px;margin:18px 0"><div style="width:40px;height:40px;border-radius:50%;background:{st.get("av", "#8e24aa")};'
            f'color:#fff;display:flex;align-items:center;justify-content:center;font-weight:500">{st.get("from", "M")[0]}</div><div><b>{E(st.get("from", ""))}</b>'
            f'<div style="font-size:12px;color:#5f6368">to me · {E(st.get("time", ""))}</div></div></div><div style="font-size:15px;line-height:1.6;color:#222" data-t="body">{st["html"]}</div>'
            f'</div></div>')
    return desk(st["clock"], chrome([(("#ea4335", "M"), st["subject"][:40] + " - Gmail")], 0, "mail.google.com/mail/u/0/#inbox/FMfcgzSAMPLE", body))


# ------------------------------------------------------------------ ChatGPT
GPT_CSS = """
.gp{height:100%;display:flex;font-family:Inter;background:#fff;color:#0d0d0d}
.gp .side{width:250px;background:#f9f9f9;padding:12px;font-size:14px;flex:none;color:#0d0d0d}
.gp .side .it{padding:8px 10px;border-radius:8px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.gp .side .it.on{background:#ececec}
.gp .main{flex:1;display:flex;flex-direction:column;align-items:center}
.gp .hd{height:56px;width:100%;display:flex;align-items:center;padding:0 18px;font-size:18px;color:#5d5d5d}
.gp .conv{width:760px;flex:1;display:flex;flex-direction:column;gap:22px;justify-content:flex-end;padding-bottom:14px;overflow:hidden}
.gp .u{align-self:flex-end;background:#f4f4f4;border-radius:22px;padding:11px 18px;font-size:16px;line-height:1.5;max-width:75%}
.gp .a{font-size:16px;line-height:1.65}
.gp .inp{width:760px;margin-bottom:22px;border:1px solid #e5e5e5;border-radius:28px;box-shadow:0 4px 14px rgba(0,0,0,.06);padding:16px 20px;font-size:16px;display:flex;align-items:center;gap:12px}
.gp .send{margin-left:auto;width:36px;height:36px;border-radius:50%;background:#0d0d0d;color:#fff;display:flex;align-items:center;justify-content:center}
"""


@screen
def chatgpt(st):
    conv = ""
    for m in st["conv"]:
        tid = f' data-t="{m[2]}"' if len(m) > 2 else ""
        conv += f'<div class="{"u" if m[0] == "u" else "a"}"{tid}>{E(m[1]) if m[0] == "u" else m[1]}</div>'
    if conv:
        i = conv.rfind('<div class="')
        conv = conv[:i] + '<div data-t="last" ' + conv[i + 5:]
    chats = st.get("chats", ["Analyze market share loss", "Competitor Keyword Analysis", "MPP Keepa History Backfill", "Schedule Email Reminders", "Set Briefing Time"])
    side = "".join(f'<div class="it{" on" if i == st.get("on", 0) else ""}">{E(c)}</div>' for i, c in enumerate(chats))
    typing = st.get("typing", "")
    body = (f'<style>{GPT_CSS}</style><div class="gp"><div class="side"><div style="padding:8px 10px 16px;font-weight:600">✎ New chat</div>'
            f'<div style="padding:4px 10px;color:#8f8f8f;font-size:12px">Chats</div>{side}</div><div class="main"><div class="hd">ChatGPT ▾</div>'
            f'<div class="conv" data-t="conv">{conv}</div><div class="inp" data-t="prompt"><span>＋</span><span style="color:{"#0d0d0d" if typing else "#8f8f8f"}">'
            f'{E(typing) if typing else "Ask anything"}</span><div class="send">↑</div></div></div></div>')
    title = chats[st.get("on", 0)]
    return desk(st["clock"], chrome([(("#0d0d0d", "◎"), title)], 0, "chatgpt.com/c/6b2a-sample", body, bookmarks=False))


# ------------------------------------------------------------------ Claude connectors + Google sign-in
@screen
def connectors(st):
    if st.get("google"):
        body = ('<div style="height:100%;background:#f0f4f9;display:flex;align-items:center;justify-content:center;font-family:Roboto">'
                '<div style="width:900px;background:#fff;border-radius:28px;padding:48px;display:flex;gap:40px" data-t="card"><div style="flex:1">'
                '<div style="font-size:26px;font-weight:500;color:#4285f4">G</div><div style="font-size:36px;margin:20px 0 10px">One last check</div>'
                '<div style="color:#444;font-size:16px">Claude wants access to your Google Account</div>'
                '<div style="margin-top:20px;border:1px solid #dadce0;border-radius:20px;padding:6px 14px;display:inline-block">shop@example.com ▾</div></div>'
                '<div style="flex:1;font-size:15px;color:#333;line-height:1.8">✓ Read, compose and send Gmail<br>✓ See and edit calendar events'
                '<div style="margin-top:60px;text-align:right"><span style="padding:10px 20px;color:#0b57d0">Cancel</span>'
                '<span style="background:#0b57d0;color:#fff;border-radius:20px;padding:10px 24px" data-t="continue">Continue</span></div></div></div></div>')
        return desk(st["clock"], chrome([(("#4285f4", "G"), "One last check")], 0, "accounts.google.com/signin/oauth/consent", body, bookmarks=False))
    rows = [("Gmail", "#ea4335", "M", st.get("n", 2)), ("Google Calendar", "#4285f4", "31", st.get("n", 2)), ("Google Drive", "#0f9d58", "▲", 1), ("Notion", "#000", "N", 0)]
    items = "".join(f'<div style="display:flex;align-items:center;gap:14px;padding:16px 18px;border-bottom:1px solid #e8e6dc"{" data-t=cal" if n_ == "Google Calendar" else ""}>'
                    f'<div style="width:36px;height:36px;border-radius:8px;background:{c};color:#fff;display:flex;align-items:center;justify-content:center;font:700 13px Inter">{ic}</div>'
                    f'<div style="flex:1"><b style="font-weight:500">{n_}</b><div style="font-size:13px;color:#73726c">{f"{k} accounts connected" if k else "Not connected"}</div></div>'
                    f'<span style="border:1px solid #d1cfc5;border-radius:8px;padding:6px 12px;font-size:13px">{"Manage" if k else "Connect"}</span></div>'
                    for n_, c, ic, k in rows)
    body = (f'<div style="display:flex;height:100%;background:#faf9f5;font-family:Inter"><div style="width:240px;background:#f5f4ee;border-right:1px solid #e8e6dc;padding:18px;'
            f'font-size:14px;line-height:2.4">Settings<br>Profile<br>Capabilities<br><b>Connectors</b><br>Plugins<br>Billing</div><div style="flex:1;padding:36px 48px">'
            f'<div style="font:600 26px Serif4">Connectors</div><div style="margin:18px 0;border:1px solid #e0ddd2;border-radius:12px;padding:10px 14px;width:420px;'
            f'background:#fff" data-t="search">🔍 {E(st.get("search", "Search"))}</div><div style="background:#fff;border:1px solid #e8e6dc;border-radius:14px" data-t="list">{items}</div>'
            f'<div style="margin-top:16px;color:#c96442;font-size:14px" data-t="addacct">＋ Add another account</div></div></div>')
    return desk(st["clock"], chrome([(("#d97757", "✳"), "Connectors - Claude")], 0, "claude.ai/settings/connectors", body, bookmarks=False))


# ------------------------------------------------------------------ store (robot gift)
@screen
def shop(st):
    stage = st.get("stage", "search")
    head = ('<div style="height:64px;background:#0071dc;display:flex;align-items:center;gap:18px;padding:0 24px;color:#fff;font-family:Inter">'
            '<b style="font-size:22px">✱ Shop</b><div style="flex:1;height:40px;background:#fff;border-radius:20px;color:#333;display:flex;align-items:center;padding:0 18px"'
            f' data-t="search">{E(st.get("q", "Search everything"))}</div><span data-t="cart">🛒 {st.get("cart", "")}</span></div>')
    if stage == "search":
        items = [("Blue Dancing Robot Toy", "$24.97", "#8fb3ff"), ("Pink Interactive Robot, Rechargeable, No Wi-Fi", "$37.49", "#ff9ec7"),
                 ("Talking Robot Kit", "$29.88", "#c0c0c0"), ("Mini Robot Pet", "$19.99", "#ffd27f")]
        grid = "".join(f'<div style="width:250px;font-family:Inter"{" data-t=robot" if "Pink" in n else ""}><div style="height:230px;border-radius:12px;background:#f7f7f7;display:flex;'
                       f'align-items:center;justify-content:center"><div style="width:110px;height:140px;border-radius:40px 40px 20px 20px;background:{c};position:relative">'
                       f'<div style="position:absolute;top:34px;left:22px;width:66px;height:30px;border-radius:15px;background:#222"></div>'
                       f'<div style="position:absolute;top:42px;left:34px;width:12px;height:12px;border-radius:50%;background:#7ef"></div>'
                       f'<div style="position:absolute;top:42px;left:64px;width:12px;height:12px;border-radius:50%;background:#7ef"></div></div></div>'
                       f'<div style="font-weight:700;font-size:20px;margin-top:10px">{p}</div><div style="font-size:14px;color:#333;margin:4px 0 10px">{n}</div>'
                       f'<span style="background:#0071dc;color:#fff;border-radius:18px;padding:7px 16px;font-size:14px"{" data-t=add" if "Pink" in n else ""}>＋ Add</span></div>'
                       for n, p, c in items)
        inner = f'<div style="padding:26px 30px;font-family:Inter"><div style="font-size:18px;margin-bottom:18px">Results for "{E(st.get("q", ""))}"</div><div style="display:flex;gap:26px">{grid}</div></div>'
        if st.get("empty"):
            inner = (f'<div style="padding:60px;font-family:Inter;text-align:center" data-t="robot"><div style="font-size:54px">🤖❓</div><div style="font:700 24px Inter;margin-top:12px">'
                     f'We couldn\'t find "{E(st.get("q", ""))}"</div><div style="color:#555;margin-top:8px">Try checking your spelling or use more general terms</div></div>')
    elif stage == "cart":
        inner = ('<div style="padding:30px;font-family:Inter;display:flex;gap:30px"><div style="flex:1;border:1px solid #e3e4e5;border-radius:12px;padding:20px">'
                 '<b style="font-size:22px">Cart (1 item)</b><div style="display:flex;gap:16px;margin-top:18px"><div style="width:90px;height:90px;border-radius:10px;background:#ffe3f0"></div>'
                 '<div>Pink Interactive Robot, Rechargeable, No Wi-Fi<div style="font-weight:700;margin-top:6px">$37.49</div></div></div></div>'
                 '<div style="width:340px;border:1px solid #e3e4e5;border-radius:12px;padding:20px" data-t="checkout"><div style="font-size:16px">Subtotal <b style="float:right">$37.49</b></div>'
                 '<div style="margin-top:20px;background:#0071dc;color:#fff;border-radius:22px;padding:12px;text-align:center">Continue to checkout</div></div></div>')
    else:
        inner = ('<div style="padding:60px;font-family:Inter;text-align:center" data-t="thanks"><div style="font-size:64px">🎁</div><div style="font:700 30px Inter;margin:14px 0">Thanks for your order!</div>'
                 '<div style="color:#444">Pink Interactive Robot · arriving before Christmas</div></div>')
    return desk(st["clock"], chrome([(("#0071dc", "✱"), "Shop")], 0, "shop.example.com/search", head + inner))


# ------------------------------------------------------------------ Seller Central manage orders
@screen
def sc_orders(st):
    rows = ""
    for i in range(6):
        rows += (f'<tr{" data-t=o" + str(i) if True else ""}><td><b>{i + 1} hr ago</b><br>12/23/2026</td><td><span class="lnk"><b>112-555{i}193-77810{i}4</b></span><br>Buyer name: Sample Buyer<br>'
                 f'Sales channel: Amazon.com</td><td>Personalized Stationery Set, Sample Design {i + 1}<br>SKU: PS-SAMPLE-{20 + i}<br>Quantity: 1</td>'
                 f'<td><span class="pill" style="background:#232f3e;color:#fff">Unshipped</span><br>Ship by: Dec 28</td>'
                 f'<td><span class="gb" style="display:block;margin-bottom:6px;background:#ffd814;border-color:#fcd200">Buy Shipping</span><span class="gb">Print packing slip</span></td></tr>')
    p, u = st.get("pending", 5), st.get("unshipped", 74)
    body = (f'<div style="display:flex;align-items:baseline;gap:12px"><div class="h1" style="margin-bottom:6px">Manage Orders</div><span class="lnk" style="font-size:13px">Learn more | Video tutorials</span></div>'
            f'<div style="font-size:13px;color:#565959;margin-bottom:10px">Seller fulfilled</div><div class="tabsr"><span data-t="pending">{p} Pending</span>'
            f'<span class="on" data-t="unshipped">{u} Unshipped</span><span>Canceled</span><span>Shipped</span></div>'
            f'<div style="font-size:13px;margin-bottom:12px">Quick Filters: <span class="lnk">3 Ship by today</span> · <span class="lnk" data-t="late">1 Verge of Late Shipment</span></div>'
            f'<table class="t"><tr><th>Order date</th><th>Order details</th><th>Product name</th><th>Order Status</th><th>Action</th></tr>{rows}</table>')
    page = f"<style>{SC_CSS}</style>" + sc_page("Amazon", "sellercentral.amazon.com/orders-v3/mfn/unshipped", body)
    if st.get("ext"):
        page += ('<div style="position:absolute;right:40px;top:98px;width:360px;background:#fff;border-radius:10px;box-shadow:0 10px 36px rgba(0,0,0,.35);font-family:Inter;z-index:30;'
                 'padding:16px" data-t="ext"><div style="display:flex;align-items:center;gap:10px;font-weight:700"><div style="width:26px;height:26px;border-radius:6px;background:#e8547f;'
                 'color:#fff;display:flex;align-items:center;justify-content:center">M</div>MPP Order Downloader v23</div><div style="font-size:12px;color:#666;margin:8px 0 14px">'
                 f'{st.get("tabs", 5)} order tabs open</div><div style="background:#e8547f;color:#fff;border-radius:8px;padding:12px;text-align:center;font-weight:600" data-t="scrape">'
                 '⬇ Scrape Open Order Tabs + Download JSON</div><div style="margin-top:10px;border:1px solid #ddd;border-radius:8px;padding:10px;text-align:center;font-size:13px">PRINT LOGS</div></div>')
    if st.get("saved"):
        page += O.toast("Chrome", "Download complete", "mpp-indesign-orders (17).json · 14 KB")
    return desk(st["clock"], page)


# ------------------------------------------------------------------ Keepa product finder
@screen
def keepa(st):
    prods = st.get("prods", [("Competitor A Personalized Stationery for Women, Note Card Set", "1,204", "$24.99", "2x"),
                             ("Competitor A Personalized Stationery, Bow Flat Card", "2,877", "$22.99", ""),
                             ("Sample Shop Pink Rose Note Cards, Flat or Folded", "3,410", "$21.99", ""),
                             ("Competitor B Floral Stationery Set with Envelopes", "4,932", "$26.50", ""),
                             ("Competitor A Stationery Notepads for Kids", "6,118", "$18.99", ""),
                             ("Sample Shop Modern Stationery for Women", "7,045", "$23.99", "")])
    import math
    rows = ""
    for i, (a, b, c, _) in enumerate(prods):
        pts = " ".join(f"{x * 12},{15 + 10 * math.sin(x + i):.1f}" for x in range(11))
        rows += (f'<tr style="border-bottom:1px solid #e3e3e3" data-t="p{i}"><td style="padding:10px"><div style="width:44px;height:44px;background:#f3e6ec;border-radius:4px"></div></td>'
                 f'<td style="color:#1a6fb5">{E(a)}</td><td>#{b}</td><td>{c}</td><td><svg width="120" height="30"><polyline fill="none" stroke="#f90" stroke-width="2" points="{pts}"/></svg></td></tr>')
    body = (f'<div style="font-family:Inter;height:100%;background:#fff"><div style="height:54px;background:#2b3a4a;display:flex;align-items:center;gap:20px;padding:0 20px;color:#fff">'
            f'<b style="font-size:20px">Keepa</b><span>Product Finder</span><span>Deals</span><span>Tracking</span></div><div style="padding:20px 26px">'
            f'<div style="display:flex;gap:10px;align-items:center;margin-bottom:14px"><span style="font-size:20px;font-weight:600">Product Finder</span>'
            f'<span style="border:1px solid #ccc;border-radius:4px;padding:6px 10px;margin-left:20px" data-t="filter">Filter: {E(st.get("filter", "stationery"))}</span>'
            f'<span style="background:#2b82d9;color:#fff;border-radius:4px;padding:6px 14px">Apply</span></div><table style="width:100%;border-collapse:collapse;font-size:14px" data-t="grid">'
            f'<tr style="text-align:left;background:#f2f2f2"><th style="padding:8px"></th><th>Title</th><th>Sales Rank</th><th>Buy Box</th><th>Rank history</th></tr>{rows}</table></div></div>')
    return desk(st["clock"], chrome([(("#2b3a4a", "K"), "Product Finder")], 0, "keepa.com/#!finder", body))


# ------------------------------------------------------------------ Amazon Ads targeting with bids
ADS_CSS = """
.ad{height:100%;display:flex;flex-direction:column;font-family:Noto;background:#fff;color:#161d26}
.ad .top{height:52px;background:#232f3e;display:flex;align-items:center;gap:18px;padding:0 18px;color:#fff}
.ad table{width:100%;border-collapse:collapse;font-size:13px}
.ad th{text-align:left;font-weight:600;padding:10px;background:#f4f5f6;border-bottom:1px solid #dfe1e3}
.ad td{padding:10px;border-bottom:1px solid #eaeded}
.bid{border:1px solid #8d9096;border-radius:4px;padding:5px 8px;width:80px;display:inline-block}
.bid.on{border:2px solid #007185;background:#f0fbfc}
"""


@screen
def ads(st):
    rows = st["rows"]
    tr = ""
    for i, r in enumerate(rows):
        kw, match, imp, clk, spend, sales, bid = r[:7]
        on = st.get("edit") == i
        saved = i in st.get("saved", set())
        tr += (f'<tr data-t="r{i}" style="{"background:#f0fbfc" if on else ""}"><td>☐</td><td><b>{E(kw)}</b><div style="font-size:12px;color:#5f6b7a">{match}</div></td>'
               f'<td>{imp}</td><td>{clk}</td><td>{spend}</td><td>{sales}</td><td><span class="bid{" on" if on else ""}" data-t="bid{i}">${bid}</span>'
               + (f' <span style="background:#ff9900;border-radius:4px;padding:5px 10px;font-weight:600" data-t="save{i}">Save</span>' if on else "")
               + (' <span style="color:#067d62;font-weight:600">✓ Saved</span>' if saved and not on else "") + '</td></tr>')
    title = st.get("title", "Ad group: PS-SAMPLE-062")
    body = (f'<style>{ADS_CSS}</style><div class="ad"><div class="top"><span>☰</span><b>amazon ads</b><span style="margin-left:20px;font-size:13px">Campaign manager</span>'
            f'<span style="margin-left:auto;font-size:13px">Sample Paper Co ▾</span></div><div style="padding:18px 24px"><div style="font-size:13px;color:#5f6b7a">Campaigns › '
            f'{E(st.get("campaign", "SP - Manual - Comp Product Targeting"))}</div><div style="font-size:24px;margin:6px 0 16px" data-t="title">{E(title)}</div>'
            f'<div style="display:flex;gap:10px;margin-bottom:14px;font-size:13px"><span style="border:1px solid #8d9096;border-radius:4px;padding:6px 10px">🔍 {E(st.get("search", "Search"))}</span>'
            f'<span style="border:1px solid #8d9096;border-radius:4px;padding:6px 10px">Date range: {E(st.get("range", "Dec 22 - Dec 23, 2026"))} ▾</span>'
            f'<span style="border:1px solid #8d9096;border-radius:4px;padding:6px 10px">Filter by ▾</span></div>'
            f'<table data-t="grid"><tr><th></th><th>Targeting</th><th>Impressions</th><th>Clicks</th><th>Spend</th><th>Sales</th><th>Bid</th></tr>{tr}</table></div></div>')
    return desk(st["clock"], chrome([(("#ff9900", "a"), title + " | Amazon Ads")], 0, "advertising.amazon.com/cm/sp/campaigns/SAMPLE/targeting", body))


# ------------------------------------------------------------------ monthly report sheet with many tabs
REPORT_TABS = ["Monthly summary", "Market purchases", "MPP share", "Monthly detail", "Phrase data", "Phrase evidence", "Data notes"]


@screen
def report(st):
    tabs = list(REPORT_TABS)
    if st.get("v"):
        tabs += [f"MPP share v{st['v']}", f"Market purchases v{st['v']}"]
    active = tabs.index(st.get("tab", "Monthly summary"))
    months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]
    if "share" in st.get("tab", "").lower():
        head = ("Month", "Whole market", "Me + Competitor A", "My share", "Their share", "Note")
        vals = [(m, f"{4100 + i * 310:,}", f"{980 + i * 55:,}", f"{3.1 + (i % 5) * 0.2:.1f}%", f"{9.4 - (i % 4) * 0.3:.1f}%", "v2 fixed" if i == 11 else "") for i, m in enumerate(months)]
    elif "purchases" in st.get("tab", "").lower():
        head = ("Month", "Market", "Purchases", "Clicks", "Impressions", "Source")
        vals = [(m, ["Stationery", "Kids", "Notepads", "Camp"][i % 4], f"{1200 + i * 97:,}", f"{18000 + i * 900:,}", f"{410000 + i * 21000:,}", "SQP") for i, m in enumerate(months)]
    else:
        head = ("Market", "Dec purchases", "Change", "My share", "Status", "Core phrase")
        mk = ["Stationery for women", "Kids stationery", "Notepads", "Camp stationery", "Thank you cards", "Memorial cards", "Teacher gifts", "Realtor cards", "Pet stationery", "Baby shower"]
        vals = [(m, f"{900 + i * 133:,}", f"{['+', '-'][i % 2]}{3 + i % 7}%", f"{2.5 + (i % 6) * 0.4:.1f}%", ["↑ growing", "↓ losing", "→ flat"][i % 3], m.split()[0].lower()) for i, m in enumerate(mk)]
    rows = ""
    for r in range(1, 30):
        cells = head if r == 1 else (vals[r - 2] if r - 2 < len(vals) else [""] * 6)
        sty = ' style="font-weight:700;background:#fde4ec"' if r == 1 else ""
        rows += f'<tr{sty}><td class="rh">{r}</td>' + "".join(f"<td>{E(c)}</td>" for c in cells) + "</tr>"
    body = sheets_frame("MPP Core Markets Monthly Report 2026", rows, "A1", head[0], tabs, cols="ABCDEF", active=active, widths=[180, 140, 160, 110, 110, 160])
    body = body.replace('<div class="tabsb">', '<div class="tabsb" data-t="tabs">')
    return desk(st["clock"], chrome([(("#0f9d58", "▦"), "MPP Core Markets Monthly Report 2026 - Google Sheets")], 0, "docs.google.com/spreadsheets/d/1sAmPLe-markets/edit", body))


# ------------------------------------------------------------------ Etsy Ads
@screen
def etsy_ads(st):
    items = [("Kids Personalized Giraffe Stationery Set", "KS170", "$0.61", "#f7d67e"), ("Bernese Mountain Dog Stationery With Name", "PS236", "$0.44", "#c9a27e"),
             ("Family Floral Stationery, Folded Note Cards", "FS033", "$0.38", "#f4b6c9"), ("Unicorn Stationery Set, Kids Thank You Cards", "KS064", "$0.52", "#d7b6ff"),
             ("Patriotic Flag Stationery Set", "PS283", "$0.29", "#9fc3ff"), ("Boxer Dog Stationery With Name", "PS237", "$0.33", "#e8c28f")]
    hl = st.get("hl", -1)
    rows = "".join(f'<tr style="border-bottom:1px solid #e1e3df;{"background:#fdf0e6" if i == hl else ""}" data-t="e{i}"><td style="padding:12px"><div style="width:56px;height:56px;'
                   f'border-radius:6px;background:{c}"></div></td><td style="color:#222">{E(n)}<div style="font-size:12px;color:#595959">{k}</div></td><td>{110 + i * 37}</td>'
                   f'<td>{3 + i}</td><td>{sp}</td><td>{"On" if i != 4 else "Off"}</td></tr>' for i, (n, k, sp, c) in enumerate(items))
    body = (f'<div style="display:flex;height:100%;font-family:Inter;background:#fff"><div style="width:220px;background:#f5f5f1;padding:18px;font-size:14px;line-height:2.4">'
            f'<b style="color:#f1641e;font-size:20px">Etsy</b><br>Dashboard<br>Listings<br>Orders & Shipping<br><b>Marketing</b><br>&nbsp;&nbsp;Etsy Ads<br>Stats</div>'
            f'<div style="flex:1;padding:26px 30px"><div style="display:flex;align-items:center"><div style="font:600 26px Serif4">Etsy Ads</div>'
            f'<span style="margin-left:auto;background:#222;color:#fff;border-radius:24px;padding:10px 20px;font-size:14px" data-t="create">Create ad group</span></div>'
            f'<div style="margin:16px 0;font-size:14px;color:#595959">Daily budget $15.00 · Last 30 days</div><table style="width:100%;border-collapse:collapse;font-size:14px" data-t="grid">'
            f'<tr style="text-align:left;color:#595959"><th></th><th>Listing</th><th>Views</th><th>Clicks</th><th>Spend</th><th>Advertising</th></tr>{rows}</table></div></div>')
    return desk(st["clock"], chrome([(("#f1641e", "E"), "Etsy Ads - Etsy")], 0, "etsy.com/your/shops/me/advertising", body))


# ------------------------------------------------------------------ order claimer sheet
@screen
def claimer(st):
    head = ("Date", "Team member", "Amazon", "Etsy", "Shopify", "Total", "Reprints", "Notes")
    data = [("12/22", "Team member A", "31", "6", "4", "37", "0", st.get("note", "half day")), ("12/22", "Team member B", "28", "9", "2", "39", "1", ""),
            ("12/22", "Team member C", "35", "4", "3", "42", "0", ""), ("12/23", "Team member B", "22", "7", "1", "30", "0", ""), ("12/23", "Team member C", "26", "3", "2", "31", "1", "")]
    rows = ""
    for r in range(1, 30):
        cells = head if r == 1 else (data[r - 2] if r - 2 < len(data) else [""] * 8)
        sty = ' style="font-weight:700;background:#e6f4ea"' if r == 1 else ""
        tds = ""
        for j, c in enumerate(cells):
            extra = ""
            if r == 2 and j == 4:
                extra = ' style="background:#fce8e6;font-weight:700" data-t="shop"'
            if r == 2 and j == 7:
                extra = f' style="background:{"#fff7d6" if st.get("note2") else "#fff"};white-space:normal" data-t="note"'
                c = st.get("note2") or c
            tds += f"<td{extra}>{E(c)}</td>"
        rows += f'<tr{sty}><td class="rh">{r}</td>{tds}</tr>'
    body = sheets_frame("Order Claimer v2", rows, "H2", st.get("note2") or "half day", ["Daily totals", "Claims", "Print log"], cols="ABCDEFGH",
                        widths=[70, 150, 80, 70, 80, 70, 80, 380])
    return desk(st["clock"], chrome([(("#0f9d58", "▦"), "Order Claimer v2 - Google Sheets")], 0, "docs.google.com/spreadsheets/d/1sAmPLe-claimer/edit", body))


# ------------------------------------------------------------------ memorial order + Gemini side panel
@screen
def gemini(st):
    body = ('<div class="h1">Order details</div><div style="font-size:13px;margin-bottom:14px">Order ID: <b>113-5550609-7584260</b> · Memorial Prayer Cards, Set of 50</div>'
            '<div class="card" style="width:620px"><b>Customization</b><div style="margin-top:10px;font-size:14px;line-height:1.7;background:#f7f7f7;border-radius:8px;padding:12px" data-t="cust">'
            'Name: <b>In loving memory of Sample Name</b><br>Dates: 1941 – 2026<br>Personalized text: <i>"thank you all for the love and the prayers for our mother she is with god now"</i></div></div>')
    page = f"<style>{SC_CSS}</style>" + sc_page("Amazon", "sellercentral.amazon.com/orders-v3/order/113-5550609-7584260", body)
    conv = "".join(f'<div style="{"align-self:flex-end;background:#e9eef6" if w == "u" else "background:#fff"};border-radius:14px;padding:10px 14px;margin:6px 0;max-width:92%;font-size:14px;line-height:1.5">{E(t)}</div>'
                   for w, t in st.get("conv", []))
    page += ('<div style="position:absolute;right:0;top:124px;bottom:48px;width:400px;background:#f0f4f9;border-left:1px solid #dadce0;font-family:Roboto;display:flex;flex-direction:column;'
             f'z-index:25" data-t="panel"><div style="padding:14px 16px;font-weight:500">✦ Gemini</div><div style="flex:1;padding:0 14px;display:flex;flex-direction:column;justify-content:flex-end">{conv}</div>'
             f'<div style="margin:12px;background:#fff;border-radius:24px;padding:12px 16px;font-size:14px;color:{"#1f1f1f" if st.get("typing") else "#777"}" data-t="prompt">'
             f'{E(st.get("typing") or "Enter a prompt for Gemini")}</div></div>')
    return desk(st["clock"], page)


# ------------------------------------------------------------------ InDesign scripts panel
@screen
def id_scripts(st):
    files = st.get("files", 0)
    names = ["Sample Order A - 20 - FLD.indd", "RA - Sample Order A - 20 - WHITE.indd", "PS-SAMPLE-364.indd", "Sample Order B - 30 - FLD.indd", "RA - Sample Order B - 30 - WHITE.indd"]
    lst = "".join(f'<div style="padding:5px 8px;{"background:#2d4f7c" if i == files - 1 else ""}">📄 {n}</div>' for i, n in enumerate(names[:files]))
    body = ('<div style="height:100%;background:#323232;color:#ddd;display:flex;flex-direction:column;font-family:Noto">'
            '<div style="height:34px;background:#2b2b2b;display:flex;align-items:center;gap:16px;padding:0 12px;font-size:12px"><b style="background:#49021f;color:#ff3366;padding:2px 6px;border-radius:3px">Id</b>'
            'File &nbsp; Edit &nbsp; Layout &nbsp; Type &nbsp; Object &nbsp; Table &nbsp; View &nbsp; Window &nbsp; Help</div>'
            '<div style="flex:1;display:flex"><div style="width:44px;background:#2b2b2b"></div><div style="flex:1;background:#535353;display:flex;align-items:center;justify-content:center">'
            '<div style="width:460px;height:640px;background:#fff;color:#6a4b8a;text-align:center;font-family:Serif4;padding-top:110px;position:relative"><div style="font-size:14px;letter-spacing:4px">THANK YOU</div>'
            '<div style="font-size:46px;font-style:italic;margin:22px 0">Sample Name</div><div style="position:absolute;inset:26px;border:1px solid #c9b6e6"></div></div></div>'
            '<div style="width:300px;background:#2b2b2b;padding:10px;font-size:13px"><div style="background:#3a3a3a;padding:6px 8px;font-weight:600">Scripts</div>'
            '<div style="padding:6px 8px">▾ User</div><div style="padding:5px 20px">ADD PROOF WATERMARK</div>'
            f'<div style="padding:5px 20px;{"background:#2d4f7c;color:#fff" if st.get("hl") else ""}" data-t="create">CREATE FILES</div><div style="padding:5px 20px">EXPORT PRINT PDF</div>'
            f'<div style="margin-top:20px;background:#3a3a3a;padding:6px 8px;font-weight:600">Created today</div><div data-t="files">{lst}</div></div></div></div>')
    w = '<div class="w" style="left:0;top:0;right:0;bottom:48px;border-radius:0">' + body + '</div>'
    return desk(st["clock"], w, on=("id",))


# ------------------------------------------------------------------ save-as into startup scripts
@screen
def startup_save(st):
    body = explorer(["Local Disk (C:)", "Program Files", "Adobe", "Adobe InDesign", "Scripts", "startup scripts"],
                    [("mpp-indesign-logger.jsx", "12/23/2026 3:48 PM" if st.get("saved") else "10/2/2026 8:33 AM", "JSX File", "21 KB")], sel=0 if st.get("saved") else None)
    w = window("startup scripts - File Explorer", body, 40, 60, 1200, 700, "explorer", tid="explorer")
    if st.get("dialog"):
        w += window("Save as", '<div style="padding:16px;font-size:13px;background:#f9f9f9;height:100%"><div style="line-height:2">📌 startup scripts (pinned)<br>🖥 Desktop (pinned)<br>⬇ Downloads</div>'
                    '<div style="display:flex;gap:10px;align-items:center;margin-top:12px"><span style="width:80px">File name:</span><div style="flex:1;border:1px solid #0067c0;padding:5px;background:#fff">'
                    'mpp-indesign-logger.jsx</div></div><div style="display:flex;justify-content:flex-end;gap:6px;margin-top:14px"><span class="btn pri" data-t="save">Save</span><span class="btn">Cancel</span></div></div>',
                    260, 780, 760, 300, "claude", tid="saveas")
    return desk(st["clock"], w, on=("explorer",))


# ------------------------------------------------------------------ pizza
@screen
def pizza(st):
    added = st.get("added")
    items = [("Margherita", "$20.00", "#e94e3c"), ("Pepperoni", "$22.00", "#c0392b"), ("Veggie", "$21.00", "#27ae60")]
    cards = "".join(f'<div style="width:300px;border:1px solid #eee;border-radius:14px;overflow:hidden"{" data-t=marg" if n == "Margherita" else ""}><div style="height:170px;background:radial-gradient(circle,{c} 0 38%,#f3c77a 39% 46%,#fff8ee 47%)"></div>'
                    f'<div style="padding:14px"><b style="font-size:18px">{n}</b><div style="margin:6px 0 12px">{p}</div><span style="background:#222;color:#fff;border-radius:20px;padding:8px 16px;font-size:14px"'
                    f'{" data-t=add" if n == "Margherita" else ""}>{"✓ Added" if added and n == "Margherita" else "Add to cart"}</span></div></div>' for n, p, c in items)
    body = (f'<div style="font-family:Inter;padding:26px 34px"><div style="display:flex;align-items:center"><b style="font-size:26px">🍕 Sample Pizza Co.</b>'
            f'<span style="margin-left:auto;border:1px solid #222;border-radius:20px;padding:8px 16px" data-t="cart">🛒 {"1 item · $20.00" if added else "Cart"}</span></div>'
            f'<div style="color:#666;margin:6px 0 22px">Pickup · ready in 25 min</div><div style="display:flex;gap:24px">{cards}</div></div>')
    return desk(st["clock"], chrome([(("#e94e3c", "🍕"), "Order Online - Sample Pizza Co.")], 0, "order.samplepizza.example/menu", body))


@screen
def blank(st):
    return desk(st["clock"], "")


# ------------------------------------------------------------------ render
if __name__ == "__main__":
    from dec23_plan import screen_jobs
    jobs = screen_jobs()
    if len(sys.argv) > 2:
        jobs = [j for j in jobs if j[0] in sys.argv[2:] or j[1] in sys.argv[2:]]
    O.render(sys.argv[1], jobs)
