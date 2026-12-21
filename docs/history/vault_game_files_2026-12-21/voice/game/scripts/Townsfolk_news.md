POSITION Voice recording script v2 (Claude): OPTION, paper only. Exported from the game's own line files by `Claude/scripts/voice_export_game.py`; re-run after any line change. Words are Luna's to rewrite; casting is Oriid's.

**Townsfolk (news)** · supporting role · casting's call · adult

Voice: natural and conversational; a real person at a real distance. Range in these lines: matter-of-fact, warm, grieving. 90 cues, 1034 words, about 7.5 minutes clean.


# Townsfolk (news): recording script


### Townsfolk news · `townsfolk_news`

**townsfolk_news:townsfolk_news.bounty_paid.any.1** · P4 barks · matter-of-fact, 3/5 · about 3.6 s (max 6)
> They say you finished {what}. Paid in full.

- Before: (fires on: bounty_paid any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.bounty_paid.any.2** · P4 barks · matter-of-fact, 3/5 · about 3.6 s (max 6)
> {what}, done. The board clerk was very pleased.

- Before: (fires on: bounty_paid any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.bounty_paid.any.3** · P4 barks · matter-of-fact, 3/5 · about 2.8 s (max 5)
> Heard about {what}. Nice work. Tidy.

- Before: (fires on: bounty_paid any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.bounty_paid.by_job.guard.1** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> {what}. Saved us the walk. Don't make a habit of it.

- Before: (fires on: bounty_paid.by_job.guard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.bounty_paid.by_job.fence.1** · P4 barks · warm, 3/5 · about 4.0 s (max 6)
> {what}? That cost a friend of mine some business.

- Before: (fires on: bounty_paid.by_job.fence)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.bounty_paid.by_job.letter_runner.1** · P4 barks · matter-of-fact, 3/5 · about 6.4 s (max 9)
> I carried the news about {what} to three streets. You're my best route this week.

- Before: (fires on: bounty_paid.by_job.letter_runner)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_helped.any.1** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> You stopped for them on the road. {what}. Not many would.

- Before: (fires on: road_helped any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_helped.any.2** · P4 barks · matter-of-fact, 3/5 · about 3.2 s (max 5)
> The carters are talking about you. {what}.

- Before: (fires on: road_helped any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_helped.any.3** · P4 barks · curious, 3/5 · about 4.8 s (max 7)
> Word came in about {what}. A stranger helped, they said. You?

- Before: (fires on: road_helped any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.road_helped.by_job.carter.1** · P4 barks · warm, 3/5 · about 4.0 s (max 6)
> {what}. That could have been my wagon. Thank you.

- Before: (fires on: road_helped.by_job.carter)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_helped.by_job.settler.1** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> We heard about {what} out past the farms. People remember who stopped.

- Before: (fires on: road_helped.by_job.settler)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_helped.overheard.1.1** · P4 barks · curious, 3/5 · about 2.4 s (max 4)
> Did you hear about {what}?

- Before: (fires on: road_helped overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.road_helped.overheard.1.2** · P4 barks · matter-of-fact, 3/5 · about 2.4 s (max 4)
> Someone stopped and helped. Imagine.

- Before: (fires on: road_helped overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_left.any.1** · P4 barks · curious, 3/5 · about 4.4 s (max 7)
> Someone rode past {what} and kept going. Was that you?

- Before: (fires on: road_left any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.road_left.any.2** · P4 barks · matter-of-fact, 3/5 · about 3.2 s (max 5)
> {what}. Nobody stopped. That's what they're saying.

- Before: (fires on: road_left any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_left.any.3** · P4 barks · matter-of-fact, 3/5 · about 4.0 s (max 6)
> The road was bad yesterday. {what}. No help came.

- Before: (fires on: road_left any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_left.evil.1** · P4 barks · matter-of-fact, 3/5 · about 4.4 s (max 7)
> You were there, at {what}. You kept walking. People noticed.

- Before: (fires on: road_left evil)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_left.overheard.1.1** · P4 barks · matter-of-fact, 3/5 · about 2.0 s (max 4)
> Nobody helped at {what}.

- Before: (fires on: road_left overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.road_left.overheard.1.2** · P4 barks · matter-of-fact, 3/5 · about 2.4 s (max 4)
> Somebody saw. Somebody always sees.

- Before: (fires on: road_left overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_warden.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> They say you put down a Warden. The thing that leads them.

- Before: (fires on: slew_warden any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_warden.any.2** · P4 barks · grieving, 3/5 · about 5.2 s (max 8)
> A Warden, dead? By your hand? Sit down, I'll pour you one.

- Before: (fires on: slew_warden any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_warden.any.3** · P4 barks · matter-of-fact, 3/5 · about 4.0 s (max 6)
> The Wardens don't run. I heard you didn't either.

- Before: (fires on: slew_warden any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_warden.by_job.guard.1** · P4 barks · grieving, 3/5 · about 5.2 s (max 8)
> A Warden. We lost a patrol to one last winter. Thank you.

- Before: (fires on: slew_warden.by_job.guard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_warden.by_job.busker.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> I'm writing a song about the Warden. You won't like it. It rhymes.

- Before: (fires on: slew_warden.by_job.busker)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_hulk.any.1** · P4 barks · grieving, 3/5 · about 4.4 s (max 7)
> One of those big brutes is dead, they say. You?

- Before: (fires on: slew_hulk any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.slew_hulk.any.2** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> You fought a Hulk and walked away. I'd still be shaking.

- Before: (fires on: slew_hulk any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_hulk.any.3** · P4 barks · grieving, 3/5 · about 5.6 s (max 8)
> The Hulk on the road is gone. The carters are going out again.

- Before: (fires on: slew_hulk any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_hulk.by_job.smith.1** · P4 barks · matter-of-fact, 3/5 · about 6.8 s (max 10)
> Bring me a piece of its glove sometime. I want to see what they're made of.

- Before: (fires on: slew_hulk.by_job.smith)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_binder.any.1** · P4 barks · grieving, 3/5 · about 3.6 s (max 6)
> The wasp thing is dead? Thank the walls.

- Before: (fires on: slew_binder any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_binder.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> You killed a Binder. My cousin saw one once. Never slept right after.

- Before: (fires on: slew_binder any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_binder.by_job.farmer.1** · P4 barks · grieving, 3/5 · about 5.2 s (max 8)
> The Binder's dead? I'll let the children back in the fields tomorrow.

- Before: (fires on: slew_binder.by_job.farmer)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_captain.any.1** · P4 barks · matter-of-fact, 3/5 · about 4.0 s (max 6)
> {what} is down. The whole street heard by noon.

- Before: (fires on: slew_captain any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_captain.any.2** · P4 barks · curious, 3/5 · about 4.0 s (max 6)
> They're saying {what} fell to you. Is it true?

- Before: (fires on: slew_captain any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.slew_captain.any.3** · P4 barks · grieving, 3/5 · about 4.8 s (max 7)
> {what}, dead. Standing, they say. Like they always said it would.

- Before: (fires on: slew_captain any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_captain.by_job.guard.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> {what}. We've had a drawing of that face on the wall for years.

- Before: (fires on: slew_captain.by_job.guard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.slew_captain.overheard.1.1** · P4 barks · curious, 3/5 · about 2.4 s (max 4)
> {what} fell. Did you hear?

- Before: (fires on: slew_captain overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.slew_captain.overheard.1.2** · P4 barks · matter-of-fact, 3/5 · about 2.8 s (max 5)
> Didn't run, they say. Never ran.

- Before: (fires on: slew_captain overheard)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.calmed.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> You calmed the reef warden? Without a blade? The fishers can't stop talking.

- Before: (fires on: calmed any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.calmed.any.2** · P4 barks · grieving, 3/5 · about 6.4 s (max 9)
> The old shell guard on the reef has gone quiet. They say that was you.

- Before: (fires on: calmed any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.calmed.by_job.dock_porter.1** · P4 barks · curious, 3/5 · about 5.6 s (max 8)
> The reef boats are out again. Fish on every cart. You did that?

- Before: (fires on: calmed.by_job.dock_porter)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.sky_whale.any.1** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> You saw a sky whale? Some folk wait their whole lives.

- Before: (fires on: sky_whale any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.sky_whale.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> A whale passed over the coast, they say. Nobody hunts them. Good.

- Before: (fires on: sky_whale any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.arson.any.1** · P4 barks · matter-of-fact, 3/5 · about 6.8 s (max 10)
> Someone set a fire in the streets. The Guard wants a word with whoever did it.

- Before: (fires on: arson any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.arson.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Fire, on purpose. People saw a stranger with a light in their hand.

- Before: (fires on: arson any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.arson.any.3** · P4 barks · grieving, 2/5 · about 5.6 s (max 8)
> We lost a stall to that fire. If I find who lit it...

- Before: (fires on: arson any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; trails off; leave the end open

**townsfolk_news:townsfolk_news.arson.evil.1** · P4 barks · matter-of-fact, 3/5 · about 6.0 s (max 9)
> I know it was you. Everyone knows. Nobody will say it to your face.

- Before: (fires on: arson evil)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_lamps.any.1** · P4 barks · matter-of-fact, 3/5 · about 6.4 s (max 9)
> Have you seen the lanes at night? Lit end to end. Somebody paid for that.

- Before: (fires on: works_lamps any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_lamps.any.2** · P4 barks · matter-of-fact, 3/5 · about 7.2 s (max 10)
> New lamps on our street. My mother walked to the bakery after dark. First time in years.

- Before: (fires on: works_lamps any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_lamps.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_lamps good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_lamps.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for lamps (any stage). good: a known-hero player.

- Before: (fires on: works_lamps about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_wells.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> The pump on our corner runs clean now. Somebody paid for the digging.

- Before: (fires on: works_wells any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_wells.any.2** · P4 barks · matter-of-fact, 3/5 · about 6.8 s (max 10)
> A fire started two doors down and the brigade had it out before the kettle boiled.

- Before: (fires on: works_wells any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_wells.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_wells good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_wells.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for wells (any stage). good: a known-hero player.

- Before: (fires on: works_wells about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_market.any.1** · P4 barks · curious, 3/5 · about 5.2 s (max 8)
> The Market Hall's open. Dry stalls, honest weights. Who paid for that?

- Before: (fires on: works_market any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing; lift on the last word, do not over-sell the question

**townsfolk_news:townsfolk_news.works_market.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> Bread's cheaper. Don't ask me why. Somebody gave the Council a fortune.

- Before: (fires on: works_market any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_market.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_market good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_market.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for market (any stage). good: a known-hero player.

- Before: (fires on: works_market about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_harbour.any.1** · P4 barks · matter-of-fact, 3/5 · about 6.4 s (max 9)
> More ships in the harbour than I've ever seen. Work for everyone on the quay.

- Before: (fires on: works_harbour any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_harbour.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> The sea wall held last night. Somebody's gift, they say. Nobody knows whose.

- Before: (fires on: works_harbour any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_harbour.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_harbour good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_harbour.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for harbour (any stage). good: a known-hero player.

- Before: (fires on: works_harbour about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_roads.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Rail fare's down. I rode to the farms just to look at them.

- Before: (fires on: works_roads any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_roads.any.2** · P4 barks · matter-of-fact, 4/5 · about 4.4 s (max 7)
> They rebuilt the burned village in a week. A week!

- Before: (fires on: works_roads any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_roads.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_roads good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_roads.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for roads (any stage). good: a known-hero player.

- Before: (fires on: works_roads about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_mending.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> The free ward took my brother in and didn't ask for a mark.

- Before: (fires on: works_mending any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_mending.any.2** · P4 barks · matter-of-fact, 3/5 · about 6.0 s (max 9)
> The House of Mending. Somebody paid for it. I'd like to shake their hand.

- Before: (fires on: works_mending any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_mending.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_mending good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_mending.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for mending (any stage). good: a known-hero player.

- Before: (fires on: works_mending about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_walls.any.1** · P4 barks · matter-of-fact, 4/5 · about 4.4 s (max 7)
> They've mended the wall. And bells! Bells on the towers.

- Before: (fires on: works_walls any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_walls.any.2** · P4 barks · warm, 3/5 · about 5.2 s (max 8)
> The walls are higher. I sleep a little better. Only a little.

- Before: (fires on: works_walls any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_walls.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_walls good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_walls.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for walls (any stage). good: a known-hero player.

- Before: (fires on: works_walls about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_archive.any.1** · P4 barks · matter-of-fact, 3/5 · about 6.4 s (max 9)
> The Archive's open. I read about my own street. It used to be a swamp.

- Before: (fires on: works_archive any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_archive.any.2** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> The noon reading was about tax. I stayed anyway. Everyone stayed.

- Before: (fires on: works_archive any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_archive.good.1** · P4 barks · warm, 3/5 · about 6.0 s (max 9)
> They say it was you who paid for it. Is that true? Thank you.

- Before: (fires on: works_archive good)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.works_archive.about** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Townsfolk news when CityWorks.Finished fires for archive (any stage). good: a known-hero player.

- Before: (fires on: works_archive about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.sludge.any.1** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> Someone burned out the black pools by the road. The air's better already.

- Before: (fires on: sludge any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.sludge.any.2** · P4 barks · matter-of-fact, 3/5 · about 4.8 s (max 7)
> They say you cleared the sludge. The Cult won't like that.

- Before: (fires on: sludge any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.sludge.about** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> [DRAFT - Claude AI thread] Cult life (CultLife.cs); story thread may rewrite.

- Before: (fires on: sludge about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.hostages_freed.any.1** · P4 barks · matter-of-fact, 3/5 · about 6.0 s (max 9)
> You brought the prisoners home. Their families are crying in the street. Good crying.

- Before: (fires on: hostages_freed any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.hostages_freed.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> {what}. They're free, and they're telling everyone the Cult isn't so strong.

- Before: (fires on: hostages_freed any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.hostages_freed.about** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> [DRAFT - Claude AI thread] Cult life (CultLife.cs); story thread may rewrite.

- Before: (fires on: hostages_freed about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.priest_slain.any.1** · P4 barks · grieving, 3/5 · about 6.0 s (max 9)
> A priest of the Cult is dead. Lock your doors tonight. They'll be angry.

- Before: (fires on: priest_slain any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.priest_slain.any.2** · P4 barks · matter-of-fact, 3/5 · about 5.6 s (max 8)
> They're saying a priest fell. The Cult's patrols are doubled on every road.

- Before: (fires on: priest_slain any)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.priest_slain.about** · P4 barks · matter-of-fact, 3/5 · about 5.2 s (max 8)
> [DRAFT - Claude AI thread] Cult life (CultLife.cs); story thread may rewrite.

- Before: (fires on: priest_slain about)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.wanted.1** · P4 barks · matter-of-fact, 3/5 · about 2.8 s (max 5)
> Don't look at them. Keep walking.

- Before: (fires on: wanted talk)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.wanted.2** · P4 barks · matter-of-fact, 3/5 · about 2.8 s (max 5)
> Guard's looking for someone like you.

- Before: (fires on: wanted talk)
- Direction: gossip: low, to a neighbour, as if the player is overhearing

**townsfolk_news:townsfolk_news.wanted.3** · P4 barks · warm, 3/5 · about 2.8 s (max 5)
> Walk on, please. I've got children.

- Before: (fires on: wanted talk)
- Direction: gossip: low, to a neighbour, as if the player is overhearing
