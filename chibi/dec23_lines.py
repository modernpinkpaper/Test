"""Lines for "what did I even do today" Day 2 (Wednesday Dec 23, 2026), from her MT Log for the day (DALIAOFFICEPC).
Each entry: (section, line). One or two sentences per line so the voice model stays steady. She talks fast.
Staff and customers are never named; anything shown on screen is a fake example. Personal and pay details stay out.
Every beat below is traced to a timestamp in the day's log (see the comment on each section).
"""
VOICE = "her"

LINES = [
    # 0. hook (14:40 print -> "Paused, Spooling Degraded"; 15:31 42 unshipped vs 74 at 8:26)
    ("hook", "[sassy] Okay. Remember day one, when the printer was paused all day? It happened again."),
    ("hook", "[sassy] I hit print at two forty, and it said paused. I'm starting to think it's personal."),
    ("hook", "[excited] This is day two of me showing you what I actually do all day running my shop, straight from my computer logs. Two days before Christmas. Let's go."),
    # 1. 8:10 morning (8:10 idle end; 8:15 interrupted transfers; 8:15 brand battle email)
    ("morning", "[neutral] Eight ten, I sit down. The girls already messaged me on Teams before I even logged in."),
    ("morning", "[neutral] First thing Windows tells me, two interrupted actions. Cancel all transfers. Great. Good morning to you too."),
    ("morning", "[excited] Then my favorite email. Every morning my script sends me a brand battle score. Basically, how my shop did against my biggest competitor yesterday."),
    ("morning", "[sassy] Today it says sixty point five percent, with a little red arrow next to them. I read it, and I archived it. We don't talk about it."),
    # 2. 8:18 calendar + connectors (8:18 ChatGPT calendar ask; 8:22 Claude connectors, two Google accounts)
    ("assist", "[neutral] Then I'm asking ChatGPT to put reminders on my calendar. Email one supplier on January fifth about a paper shipment. And email another one to confirm when they can ship it."),
    ("assist", "[neutral] And then I go into Claude and connect my Gmail and my calendar. Both accounts. Sign in, one last check, add another account, one last check again."),
    ("assist", "[sassy] It says one last check every single time. It is never the last check."),
    # 3. 8:24 the robot (Walmart search blinky bot -> just play robot -> pink emotobot, checkout 8:25)
    ("robot", "[excited] Okay, real life moment. Eight twenty four, I'm on Walmart searching blinky bot. Nothing."),
    ("robot", "[excited] Then just play robot. And there it is. A pink interactive robot. Add to cart. Checkout. Done. Ninety seconds."),
    ("robot", "[sassy] Two days before Christmas. That's not last minute, that's efficient."),
    # 4. 8:26 orders + ads bids (74 unshipped; Keepa competitor; ads bids 8:28-8:37)
    ("ads", "[neutral] Back to work. Seller Central, five pending, seventy four unshipped. That's my number for the day."),
    ("ads", "[neutral] Then I'm in Keepa looking at my competitor's listings, then straight into Amazon Ads."),
    ("ads", "[neutral] And I go ad group by ad group. This one, eighty cents down to seventy five. This one, seventy five up to a dollar. Next one. Next one."),
    ("ads", "[sassy] Pennies. I'm moving pennies around like it's my full time job. Which, apparently, it is."),
    # 5. 8:59 the report (Core Markets Monthly Report tabs; 9:00 "the report looks incorrect"; 9:05 two market purchases)
    ("report", "[neutral] Then the big project. I'm building a monthly report of all my markets. Market purchases, my share, phrase data, phrase evidence, all these tabs."),
    ("report", "[annoyed] And I open it, and I go back to ChatGPT and I type, the report looks incorrect."),
    ("report", "[neutral] Because I need two numbers each month. The whole market, and then just me and my competitor. Those are different, and it kept mixing them."),
    ("report", "[neutral] And I clicked between those tabs like thirty times. Market purchases, my share, monthly summary, back to market purchases."),
    ("report", "[sassy] By lunch it was version three. My share, version three. Market purchases, version three. We're getting there."),
    # 6. 9:24 the inbox (TikTok pitch email; archive)
    ("inbox", "[excited] Nine twenty four, I get an email. Saw your TikTok. You'd be a great fit."),
    ("inbox", "[sassy] Thank you. I know. I didn't reply yet, but I know."),
    ("inbox", "[neutral] Then I'm helping one of the girls with a shipping thing. Not an Amazon order, so just grab the shipping info, send her the new tracking, or make the label. And I went looking for a GIF that said yikes."),
    # 7. 9:40 Etsy (Etsy titles & tags sheet; "done and executed today"; Etsy Ads 9:58-10:03, create ad group)
    ("etsy", "[neutral] Then Etsy. One of the girls is fixing our Etsy titles and tags, and I told her, I need this done and executed today, with a lot of the listings already."),
    ("etsy", "[neutral] And I'm in Etsy Ads going listing by listing. The giraffe kids cards. The Bernese mountain dog stationery. Unicorn thank you cards. The patriotic flag set. The boxer dog one."),
    ("etsy", "[excited] I made a new ad group. Because if I'm going to spend money, I'm going to spend it on the giraffes."),
    # 8. 10:06 Claude email cleanup (Amazon email auto-archive rules; "yes please add it."; switched Gmail accounts)
    ("claude", "[neutral] Ten oh six, I'm back in my Claude chat about Amazon emails. It made rules to auto archive the junk ones."),
    ("claude", "[neutral] It told me the order inquiry emails are still in my inbox, over fifty of them, because those are real customers. And I said, yes please, add that."),
    ("claude", "[sassy] My inbox has thirty seven thousand emails. So, every little bit helps."),
    # 9. 10:41 kids bids spree (Keepa filter kids; KS campaigns; 10:47-10:51 nine bid saves)
    ("bids", "[neutral] Then kids stationery. I filter Keepa for kids, I look at what my competitor sells for kids, and I go into my kids campaigns."),
    ("bids", "[excited] And then I'm just saving bids. Ninety cents. Save. Ninety. Save. Eighty five. Save. Ninety. Save. Forty five. Save."),
    ("bids", "[sassy] Nine bids in four minutes. That's the fastest I've moved all day."),
    ("bids", "[neutral] Then I told ChatGPT, I target custom stationery in my ads, but I'm not getting many sales from it. So now we're looking at what my competitors do different."),
    # 10. 11:04 the team (column L skip; update before tomorrow; wish list; 3 things left)
    ("team", "[neutral] Eleven, I'm checking in with the team. One sheet says skip in column L, and I'm like, I'm confused, why does it say skip?"),
    ("team", "[neutral] And I ask for an update, because I'm off tomorrow for Christmas Eve. What's left on the wish list? Okay. Three things left. And I have thoughts about the keyword library."),
    ("team", "[calm] Then I stepped away for lunch. Thirty seven minutes. I know, because my computer knows."),
    # 11. 12:05 the AI moment (Claude bot policies; 12:44 Google Cloud new project; "what are you doing here?")
    ("ai", "[neutral] After lunch I'm asking Claude about Amazon and Etsy rules for bots. Like, what am I allowed to automate?"),
    ("ai", "[sassy] And then, I look over, and Google Cloud is open. New project. I did not open that."),
    ("ai", "[sassy] So I literally typed, hey, can you tell me what you are doing here? Turns out it was for the little tool I asked it to build, to sync my tasks between two accounts. Okay. Carry on. But tell me next time."),
    ("ai", "[neutral] Then I got an email update. My Keepa history backfill is a hundred ten out of two hundred sixty. Forty two percent. So I told ChatGPT, while we wait for that, let's keep working on the weekly report for all thirty nine markets."),
    # 12. 12:59 the order claimer (Order Claimer sheet; 4 Shopify orders not logged; note in I8)
    ("claimer", "[neutral] Then I'm in our order claimer sheet. That's where the girls claim orders and it counts what everyone did."),
    ("claimer", "[annoyed] And one of the girls had four Shopify orders that didn't count into her total. She did the work, the sheet just didn't log it."),
    ("claimer", "[neutral] So I checked each Shopify order, one by one, and I left her a note right in the sheet. Your Shopify orders didn't log into your total, so I fixed it."),
    # 13. 13:17 the memorial card (a Christian prayer; asked AI what to put; novena question)
    ("memorial", "[calm] Then a harder one. A memorial card. The customer's message was hard to understand, and we couldn't reach her."),
    ("memorial", "[calm] So one of the girls and I are trying to figure out what she meant. Is it a prayer? Is she thanking people?"),
    ("memorial", "[calm] I asked AI, do people say a novena for someone who passed? Would it be okay to use her own words, just cleaned up? We want it to be right. That one matters."),
    # 14. 13:44 the automation (scrape open order tabs + download JSON; InDesign CREATE FILES; .indd files 14:12)
    ("auto", "[excited] Okay, now my favorite part. I open a bunch of orders in Chrome. Then I click my own button. Scrape open order tabs, download JSON."),
    ("auto", "[excited] Then in InDesign I run my script, create files. And it makes the order files for me. The card, the envelope, the design. Boom, boom, boom."),
    ("auto", "[sassy] Something that used to take forever is now like two clicks. I built that. I'm very proud of that."),
    # 15. 14:00 checking the logger (Claude Mt logs project; logger should save text before/after; 15:48 new logger into startup scripts)
    ("logger", "[neutral] Then I asked Claude to check the InDesign logger. Did somebody actually type in a text box, or just open the file?"),
    ("logger", "[neutral] And it told me the logger can't tell yet. The only way to know for sure is to save the text before and after every edit."),
    ("logger", "[excited] So it made me a new version. I saved it into InDesign's startup scripts folder. Three times. Just to make sure. Restarted InDesign, and opened today's log to check it."),
    # 16. 14:40 the printer (printed the 2027 team roles workbook -> Brother printer paused)
    ("printer", "[neutral] Two forty, I'm working on plans for next year for the team. I download the workbook, I hit print."),
    ("printer", "[sassy] Paused. Spooling. Degraded. The printer saw me coming."),
    # 17. 15:31 wrap (42 unshipped; pizza; reprint label; logger check; done 15:52)
    ("wrap", "[excited] Three thirty one, I check Amazon again. Forty two unshipped. This morning it was seventy four. The girls crushed it."),
    ("wrap", "[excited] Three thirty three. Pizza near me. Margherita. Add to cart. Twenty dollars. Dinner is handled."),
    ("wrap", "[neutral] Then I reprinted one shipping label, checked my new logger one more time, and I was done by three fifty two."),
    # 18. stats (6.3 active hours, 1,416 clicks, 12 websites, bids, 74 -> 42)
    ("stats", "[excited] Okay, my day in numbers."),
    ("stats", "[neutral] Six hours of active computer time. Over fourteen hundred clicks. Twelve different websites. Nine bids saved in four minutes."),
    ("stats", "[excited] Seventy four unshipped orders down to forty two. One pink robot. One pizza. And one printer that hates me."),
    # 19. tomorrow + bye
    ("tomorrow", "[neutral] Tomorrow I'm off for Christmas Eve. But when I'm back, unpause that printer, finish the market report, version four probably, and check the new logger on every computer."),
    ("bye", "[sassy] That was Wednesday. Two days before Christmas, and I still found time to fight a printer."),
    ("bye", "[excited] Follow for day three. Merry Christmas. Bye."),
]
