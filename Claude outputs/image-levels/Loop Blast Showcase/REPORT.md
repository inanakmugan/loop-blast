# Image to level showcase

Source folder: C:/Users/inan/Loop Blast Showcase

Settings: long side 20, colours 4..6, tier Normal, master palette on, background removal on, outlines merged.
Trays and Slots per tier (medians of the shipped campaign): Normal 5/5, Hard 5/4, Very Hard 5/4.
Master entries closer than 0.120 (OKLab) to the board panel colour #3B3F6B are excluded; each image lists them in step 5.
Difficulty: Lookahead mistake-loss rate, search with 20 seeds, best try confirmed with 50; at most 24 tries; Slots from the tier's count down to 3, hidden steps 0, linked pair steps 0/1/2.

## Showcase images used

- balloon.png (1254x1254)
- cactus.png (1254x1254)
- cat.png (1254x1254)
- cupcake.png (1254x1254)
- lighthouse.png (1254x1254)
- lighthouse_blue_bands.png (1254x1254)
- lighthouse_white_bands.png (1254x1254)
- mountain_lake.png (1254x1254)
- mushroom.png (1254x1254)
- rocket_white_body.png (1254x1254)
- sailboat.png (1254x1254)
- sailboat_white_sails.png (1254x1254)
- strawberry.png (1254x1254)
- watercolor_bouquet.png (1254x1254)
- whale.png (1254x1254)

## balloon.png

![source](images/img_balloon_source.png) ![board](images/img_balloon_board.png)

- Verdict: Closest: mistake loss 5% with 20 seeds, 2% with 50 seeds; Normal band 5-20%; try 13, 3 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 3, 2 links.
- Level: levels/img_balloon.json, Board 20x20, 3 colours.
- Colours: red #E53935, yellow #FDD835, brown #8D6E63.
- Cells removed by rounding: red 90 cells, 6 removed; yellow 40 cells, 5 removed; brown 20 cells, 3 removed; orange 0 cells, 0 removed, 4 merged into brown (its nearest neighbouring colour); white 0 cells, 0 removed, 6 merged into red (its nearest neighbouring colour).
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 635175 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 164 foreground cells.
  - 3 Palette (6 asked, on 16287 pixels): 5 clusters, sizes 8519/4942/1667/617/542, 6 iterations (Converged), restart 2.
  - 3b Merged before mapping: a second brown shade (0.197 from brown, 614 px) joined brown.
  - 4 Cells by pixel vote: 5 of 5 clusters kept a cell, cells 90/45/19/4/6. No dark cluster.
  - 5 Master mapping: red #E53935 (0.040), yellow #FDD835 (0.012), brown #8D6E63 (0.130), orange #FB8C00 (0.057), white #F5F5F5 (0.020), total 0.259; excluded near the panel: navy, black.
  - 6 Cleanup: 0 cells changed, 0 islands merged, 0 specks removed, 0 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: red 90 cells, 6 removed; yellow 40 cells, 5 removed; brown 20 cells, 3 removed; orange 0 cells, 0 removed, 4 merged into brown (its nearest neighbouring colour); white 0 cells, 0 removed, 6 merged into red (its nearest neighbouring colour).
- Tries:
  - try 1: 6 colours (3 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (3 on Board), ManySmall seed 1, Slots 5, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (3 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (3 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (3 on Board), ManySmall seed 1, Slots 4, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (3 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (3 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (3 on Board), Mixed seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 1 links, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 6 colours (3 on Board), Mixed seed 1, Slots 3, 2 links, 8 Shooters, mistake loss 5%, in band; confirmed 2%, 3 points from the band
  - try 14: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 2 links, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 15: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 2 links, 5 Shooters, mistake loss 35%, 15 points from the band
  - try 16: 5 colours (3 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 5 colours (3 on Board), ManySmall seed 1, Slots 5, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 5 colours (3 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 5 colours (3 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 5 colours (3 on Board), ManySmall seed 1, Slots 4, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 5 colours (3 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 5 colours (3 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 5 colours (3 on Board), ManySmall seed 1, Slots 3, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 5 colours (3 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band

## cactus.png

![source](images/img_cactus_source.png) ![board](images/img_cactus_board.png)

- Verdict: In band: mistake loss 10% with 20 seeds, 8% with 50 seeds; Normal band 5-20%; try 12, 3 colours, FewLarge seed 1, 5 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_cactus.json, Board 20x20, 3 colours.
- Colours: green #43A047, red #E53935, orange #FB8C00.
- Cells removed by rounding: green 110 cells, 2 removed; red 40 cells, 2 removed; orange 20 cells, 0 removed; beige 0 cells, 0 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 686141 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 174 foreground cells.
  - 3 Palette (6 asked, on 16337 pixels): 4 clusters, sizes 9514/3723/2082/1018, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: a second green shade (0.127 from green, 2563 px) joined green; a second red shade (0.047 from red, 721 px) joined red.
  - 4 Cells by pixel vote: 4 of 4 clusters kept a cell, cells 106/42/20/6. No dark cluster.
  - 5 Master mapping: green #43A047 (0.049), red #E53935 (0.031), orange #FB8C00 (0.082), beige #F3D9A4 (0.064), total 0.226; excluded near the panel: navy, black.
  - 6 Cleanup: 6 cells changed, 6 islands merged, 0 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: green 110 cells, 2 removed; red 40 cells, 2 removed; orange 20 cells, 0 removed; beige 0 cells, 0 removed.
- Tries:
  - try 1: 6 colours (3 on Board), Mixed seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (3 on Board), ManySmall seed 1, Slots 5, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (3 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (3 on Board), Mixed seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (3 on Board), ManySmall seed 1, Slots 4, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (3 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (3 on Board), Mixed seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (3 on Board), Mixed seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 1 links, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 10%, in band; confirmed 8%, in band

## cat.png

![source](images/img_cat_source.png) ![board](images/img_cat_board.png)

- Verdict: Closest: mistake loss 5% with 20 seeds, 4% with 50 seeds; Normal band 5-20%; try 10, 4 colours, Mixed seed 1, 12 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_cat.json, Board 20x20, 4 colours.
- Colours: orange #FB8C00, brown #8D6E63, red #E53935, pink #F063B0.
- Cells removed by rounding: orange 130 cells, 7 removed; brown 20 cells, 7 removed; red 20 cells, 0 removed; pink 20 cells, 2 removed; white 0 cells, 0 removed.
- WARNING SubjectEatenByBackground: 243223 removed pixels are more than 0.015 from the background colour, 29.5% of the 823287 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 823287 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 208 foreground cells.
  - 3 Palette (6 asked, on 16143 pixels): 5 clusters, sizes 10416/2300/1673/1570/184, 4 iterations (Converged), restart 2.
  - 3b Merged before mapping: a second red shade (0.069 from red, 568 px) joined red.
  - 4 Cells by pixel vote: 5 of 5 clusters kept a cell, cells 136/26/22/22/2. Dark: 114773 pixels, 8.8% thin (runs of at most 62 pixels); outlines merged, 4 cells where the outline had the largest area; 13 dark details, 4 given a cell.
  - 5 Master mapping: orange #FB8C00 (0.039), brown #8D6E63 (0.278, dark: preferred entry), red #E53935 (0.026), pink #F063B0 (0.093), white #F5F5F5 (0.021), total 0.456; excluded near the panel: navy, black.
  - 6 Cleanup: 4 cells changed, 2 islands merged, 1 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: orange 130 cells, 7 removed; brown 20 cells, 7 removed; red 20 cells, 0 removed; pink 20 cells, 2 removed; white 0 cells, 0 removed.
- Tries:
  - try 1: 6 colours (4 on Board), Mixed seed 1, Slots 5, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (4 on Board), ManySmall seed 1, Slots 5, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (4 on Board), FewLarge seed 1, Slots 5, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (4 on Board), Mixed seed 1, Slots 4, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (4 on Board), ManySmall seed 1, Slots 4, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (4 on Board), FewLarge seed 1, Slots 4, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (4 on Board), Mixed seed 1, Slots 3, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (4 on Board), ManySmall seed 1, Slots 3, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (4 on Board), FewLarge seed 1, Slots 3, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (4 on Board), Mixed seed 1, Slots 3, 1 links, 12 Shooters, mistake loss 5%, in band; confirmed 4%, 1 points from the band
  - try 11: 6 colours (4 on Board), ManySmall seed 1, Slots 3, 1 links, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (4 on Board), FewLarge seed 1, Slots 3, 1 links, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 6 colours (4 on Board), Mixed seed 1, Slots 3, 2 links, 12 Shooters, mistake loss 30%, 10 points from the band
  - try 14: 6 colours (4 on Board), ManySmall seed 1, Slots 3, 2 links, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 15: 6 colours (4 on Board), FewLarge seed 1, Slots 3, 2 links, 7 Shooters, mistake loss 40%, 20 points from the band
  - try 16: 5 colours (4 on Board), Mixed seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 5 colours (4 on Board), ManySmall seed 1, Slots 5, 14 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 5 colours (4 on Board), FewLarge seed 1, Slots 5, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 5 colours (4 on Board), Mixed seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 5 colours (4 on Board), ManySmall seed 1, Slots 4, 14 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 5 colours (4 on Board), FewLarge seed 1, Slots 4, 7 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 5 colours (4 on Board), Mixed seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 5 colours (4 on Board), ManySmall seed 1, Slots 3, 14 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 5 colours (4 on Board), FewLarge seed 1, Slots 3, 7 Shooters, mistake loss 0%, 5 points from the band

## cupcake.png

![source](images/img_cupcake_source.png) ![board](images/img_cupcake_board.png)

- Verdict: In band: mistake loss 10% with 20 seeds, 14% with 50 seeds; Normal band 5-20%; try 13, 4 colours, Mixed seed 1, 10 Shooters, Trays 5, Slots 3, 2 links.
- Level: levels/img_cupcake.json, Board 20x20, 4 colours.
- Colours: pink #F063B0, orange #FB8C00, yellow #FDD835, red #E53935.
- Cells removed by rounding: pink 80 cells, 0 removed; orange 30 cells, 5 removed; yellow 20 cells, 1 removed; red 20 cells, 9 removed; green 0 cells, 0 removed, 5 merged into red (its nearest neighbouring colour); blue 0 cells, 0 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 640340 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 165 foreground cells.
  - 3 Palette (6 asked, on 16009 pixels): 6 clusters, sizes 6989/3224/2793/2336/511/156, 4 iterations (Converged), restart 2.
  - 3b Merged before mapping: nothing.
  - 4 Cells by pixel vote: 6 of 6 clusters kept a cell, cells 77/34/23/25/5/1. No dark cluster.
  - 5 Master mapping: pink #F063B0 (0.049), orange #FB8C00 (0.038), yellow #FDD835 (0.034), red #E53935 (0.081), green #43A047 (0.076), blue #1E88E5 (0.094), total 0.374; excluded near the panel: navy, black.
  - 6 Cleanup: 4 cells changed, 4 islands merged, 0 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: pink 80 cells, 0 removed; orange 30 cells, 5 removed; yellow 20 cells, 1 removed; red 20 cells, 9 removed; green 0 cells, 0 removed, 5 merged into red (its nearest neighbouring colour); blue 0 cells, 0 removed.
- Tries:
  - try 1: 6 colours (4 on Board), Mixed seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (4 on Board), ManySmall seed 1, Slots 5, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (4 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (4 on Board), Mixed seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (4 on Board), ManySmall seed 1, Slots 4, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (4 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (4 on Board), Mixed seed 1, Slots 3, 10 Shooters, mistake loss 5%, in band; confirmed 2%, 3 points from the band
  - try 8: 6 colours (4 on Board), ManySmall seed 1, Slots 3, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (4 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (4 on Board), Mixed seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (4 on Board), ManySmall seed 1, Slots 3, 1 links, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (4 on Board), FewLarge seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 20%, in band; confirmed 22%, 2 points from the band
  - try 13: 6 colours (4 on Board), Mixed seed 1, Slots 3, 2 links, 10 Shooters, mistake loss 10%, in band; confirmed 14%, in band

## lighthouse.png

![source](images/img_lighthouse_source.png) ![board](images/img_lighthouse_board.png)

- Verdict: In band: mistake loss 15% with 20 seeds, 20% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_lighthouse.json, Board 20x20, 5 colours.
- Colours: red #E53935, white #F5F5F5, blue #1E88E5, yellow #FDD835, brown #8D6E63.
- Cells removed by rounding: red 50 cells, 7 removed; purple 0 cells, 0 removed; white 20 cells, 6 removed; blue 20 cells, 0 removed; yellow 10 cells, 8 removed; brown 20 cells, 9 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 609154 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 154 foreground cells.
  - 3 Palette (6 asked, on 16031 pixels): 6 clusters, sizes 4311/2853/2736/2317/2002/1812, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: nothing.
  - 4 Cells by pixel vote: 6 of 6 clusters kept a cell, cells 56/5/27/19/22/25. Dark: 195802 pixels, 49.5% thin (runs of at most 62 pixels); outlines merged, 15 cells where the outline had the largest area; 11 dark details, 5 given a cell.
  - 5 Master mapping: red #E53935 (0.037), purple #8E24AA (0.337, dark: darkest allowed entry), white #F5F5F5 (0.014), blue #1E88E5 (0.290, dark: darkest allowed entry), yellow #FDD835 (0.016), brown #8D6E63 (0.044), total 0.738; excluded near the panel: navy, black.
  - 6 Cleanup: 5 cells changed, 1 islands merged, 2 specks removed, 1 passes.
  - 6b Small dark colours: 5 cells kept in another colour, 0 lost. Rounding: red 50 cells, 7 removed; purple 0 cells, 0 removed; white 20 cells, 6 removed; blue 20 cells, 0 removed; yellow 10 cells, 8 removed; brown 20 cells, 9 removed.
- Tries:
  - try 1: 6 colours (5 on Board), Mixed seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (5 on Board), ManySmall seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (5 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (5 on Board), Mixed seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (5 on Board), ManySmall seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (5 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (5 on Board), Mixed seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (5 on Board), Mixed seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 15%, in band; confirmed 20%, in band

## lighthouse_blue_bands.png

![source](images/img_lighthouse_blue_bands_source.png) ![board](images/img_lighthouse_blue_bands_board.png)

- Verdict: In band: mistake loss 5% with 20 seeds, 12% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_lighthouse_blue_bands.json, Board 20x20, 5 colours.
- Colours: red #E53935, cyan #4FD8F0, blue #1E88E5, yellow #FDD835, brown #8D6E63.
- Cells removed by rounding: red 50 cells, 9 removed; cyan 20 cells, 9 removed; purple 0 cells, 0 removed; blue 20 cells, 0 removed; yellow 10 cells, 8 removed; brown 20 cells, 4 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 611271 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 154 foreground cells.
  - 3 Palette (6 asked, on 16087 pixels): 6 clusters, sizes 4288/3221/2914/2288/2016/1360, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: nothing.
  - 4 Cells by pixel vote: 6 of 6 clusters kept a cell, cells 56/32/5/19/22/20. Dark: 196957 pixels, 49.8% thin (runs of at most 62 pixels); outlines merged, 13 cells where the outline had the largest area; 11 dark details, 5 given a cell.
  - 5 Master mapping: red #E53935 (0.040), cyan #4FD8F0 (0.083), purple #8E24AA (0.344, dark: darkest allowed entry), blue #1E88E5 (0.279, dark: darkest allowed entry), yellow #FDD835 (0.016), brown #8D6E63 (0.052), total 0.815; excluded near the panel: navy, black.
  - 6 Cleanup: 7 cells changed, 2 islands merged, 2 specks removed, 1 passes.
  - 6b Small dark colours: 5 cells kept in another colour, 0 lost. Rounding: red 50 cells, 9 removed; cyan 20 cells, 9 removed; purple 0 cells, 0 removed; blue 20 cells, 0 removed; yellow 10 cells, 8 removed; brown 20 cells, 4 removed.
- Tries:
  - try 1: 6 colours (5 on Board), Mixed seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (5 on Board), ManySmall seed 1, Slots 5, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (5 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (5 on Board), Mixed seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (5 on Board), ManySmall seed 1, Slots 4, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (5 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (5 on Board), Mixed seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (5 on Board), Mixed seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 1 links, 10 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 5%, in band; confirmed 12%, in band

## lighthouse_white_bands.png

![source](images/img_lighthouse_white_bands_source.png) ![board](images/img_lighthouse_white_bands_board.png)

- Verdict: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 4 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 5.
- Level: levels/img_lighthouse_white_bands.json, Board 20x20, 4 colours.
- Colours: red #E53935, purple #8E24AA, yellow #FDD835, brown #8D6E63.
- Cells removed by rounding: red 50 cells, 0 removed; purple 10 cells, 4 removed; yellow 10 cells, 6 removed; brown 20 cells, 4 removed; grey 0 cells, 0 removed, 3 merged into brown (its nearest neighbouring colour).
- WARNING SubjectEatenByBackground: 93918 removed pixels are more than 0.015 from the background colour, 20.8% of the 450361 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- 6 colours: REFUSED TooNoisy: 14 cells in islands below 3 cells, 12.5% of the foreground, at most 11.0% allowed. The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 450361 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 112 foreground cells.
  - 3 Palette (5 asked, on 16085 pixels): 5 clusters, sizes 6512/3607/3108/2021/837, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: nothing.
  - 4 Cells by pixel vote: 5 of 5 clusters kept a cell, cells 48/14/24/21/5. Dark: 101020 pixels, 44.8% thin (runs of at most 62 pixels); outlines merged, 12 cells where the outline had the largest area; 11 dark details, 4 given a cell.
  - 5 Master mapping: red #E53935 (0.042), purple #8E24AA (0.235, dark: darkest allowed entry), yellow #FDD835 (0.023), brown #8D6E63 (0.083), grey #9E9E9E (0.016), total 0.400; excluded near the panel: navy, black.
  - 6 Cleanup: 10 cells changed, 1 islands merged, 4 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: red 50 cells, 0 removed; purple 10 cells, 4 removed; yellow 10 cells, 6 removed; brown 20 cells, 4 removed; grey 0 cells, 0 removed, 3 merged into brown (its nearest neighbouring colour).
- Tries:
  - 6 colours refused: TooNoisy: 14 cells in islands below 3 cells, 12.5% of the foreground, at most 11.0% allowed.
  - try 1: 5 colours (4 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band; confirmed 0%, 5 points from the band
  - try 2: 5 colours (4 on Board), ManySmall seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 5 colours (4 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 5 colours (4 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 5 colours (4 on Board), ManySmall seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 5 colours (4 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 5 colours (4 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 5 colours (4 on Board), ManySmall seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 5 colours (4 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 5 colours (4 on Board), Mixed seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 5 colours (4 on Board), ManySmall seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 5 colours (4 on Board), FewLarge seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 5 colours (4 on Board), Mixed seed 1, Slots 3, 2 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 14: 5 colours (4 on Board), ManySmall seed 1, Slots 3, 2 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 15: 5 colours (4 on Board), FewLarge seed 1, Slots 3, 2 links, 0 Shooters, not built: Only 1 disjoint pairs of same-row neighbours fit this queue; 2 were requested.
  - try 16: 4 colours (4 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 4 colours (4 on Board), ManySmall seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 4 colours (4 on Board), FewLarge seed 1, Slots 5, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 4 colours (4 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 4 colours (4 on Board), ManySmall seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 4 colours (4 on Board), FewLarge seed 1, Slots 4, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 4 colours (4 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 4 colours (4 on Board), ManySmall seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 4 colours (4 on Board), FewLarge seed 1, Slots 3, 4 Shooters, mistake loss 0%, 5 points from the band

## mountain_lake.png

![source](images/img_mountain_lake_source.png)

- Verdict: Refused.
- WARNING SubjectEatenByBackground: 90807 removed pixels are more than 0.015 from the background colour, 6.1% of the 1466675 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- REFUSED NotSeparable: 31.6% of the edge cells match the dominant edge colour, at least 60.0% needed. The image has no plain background; use a transparent background or turn background removal off.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 1466675 foreground pixels of 1572516, edge dominance 31.6%; Board 20x20 (aspect error 0.0%), 380 foreground cells.

## mushroom.png

![source](images/img_mushroom_source.png) ![board](images/img_mushroom_board.png)

- Verdict: In band: mistake loss 15% with 20 seeds, 16% with 50 seeds; Normal band 5-20%; try 13, 3 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 3, 2 links.
- Level: levels/img_mushroom.json, Board 20x20, 3 colours.
- Colours: red #E53935, white #F5F5F5, beige #F3D9A4.
- Cells removed by rounding: red 90 cells, 7 removed; white 50 cells, 8 removed; beige 30 cells, 3 removed; orange 0 cells, 0 removed, 8 merged into beige (its nearest neighbouring colour).
- WARNING SubjectEatenByBackground: 114874 removed pixels are more than 0.015 from the background colour, 14.9% of the 769717 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 769717 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 191 foreground cells.
  - 3 Palette (6 asked, on 16377 pixels): 5 clusters, sizes 7965/5639/1832/864/77, 22 iterations (Converged), restart 2.
  - 3b Merged before mapping: a second white shade (0.047 from white, 1166 px) joined white.
  - 4 Cells by pixel vote: 4 of 5 clusters kept a cell, cells 98/62/21/10. No dark cluster.
  - 5 Master mapping: red #E53935 (0.040), white #F5F5F5 (0.012), beige #F3D9A4 (0.045), orange #FB8C00 (0.071), total 0.168; excluded near the panel: navy, black.
  - 6 Cleanup: 7 cells changed, 4 islands merged, 3 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: red 90 cells, 7 removed; white 50 cells, 8 removed; beige 30 cells, 3 removed; orange 0 cells, 0 removed, 8 merged into beige (its nearest neighbouring colour).
- Tries:
  - try 1: 6 colours (3 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (3 on Board), ManySmall seed 1, Slots 5, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (3 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (3 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (3 on Board), ManySmall seed 1, Slots 4, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (3 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (3 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (3 on Board), Mixed seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 5%, in band; confirmed 2%, 3 points from the band
  - try 11: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 1 links, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 5%, in band; confirmed 2%, 3 points from the band
  - try 13: 6 colours (3 on Board), Mixed seed 1, Slots 3, 2 links, 8 Shooters, mistake loss 15%, in band; confirmed 16%, in band

## rocket_white_body.png

![source](images/img_rocket_white_body_source.png) ![board](images/img_rocket_white_body_board.png)

- Verdict: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 3 colours, Mixed seed 1, 6 Shooters, Trays 5, Slots 5.
- Level: levels/img_rocket_white_body.json, Board 20x20, 3 colours.
- Colours: red #E53935, orange #FB8C00, blue #1E88E5.
- Cells removed by rounding: red 50 cells, 6 removed; orange 10 cells, 6 removed; blue 10 cells, 2 removed; yellow 0 cells, 0 removed, 5 merged into orange (its nearest neighbouring colour); white 0 cells, 0 removed.
- WARNING SubjectEatenByBackground: 180918 removed pixels are more than 0.015 from the background colour, 52.3% of the 345724 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 345724 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 84 foreground cells.
  - 3 Palette (6 asked, on 15715 pixels): 5 clusters, sizes 10613/1889/1847/1038/328, 5 iterations (Converged), restart 1.
  - 3b Merged before mapping: a second red shade (0.118 from red, 512 px) joined red.
  - 4 Cells by pixel vote: 5 of 5 clusters kept a cell, cells 57/11/10/5/1. No dark cluster.
  - 5 Master mapping: red #E53935 (0.039), orange #FB8C00 (0.032), blue #1E88E5 (0.109), yellow #FDD835 (0.017), white #F5F5F5 (0.022), total 0.219; excluded near the panel: navy, black.
  - 6 Cleanup: 3 cells changed, 2 islands merged, 0 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: red 50 cells, 6 removed; orange 10 cells, 6 removed; blue 10 cells, 2 removed; yellow 0 cells, 0 removed, 5 merged into orange (its nearest neighbouring colour); white 0 cells, 0 removed.
- Tries:
  - try 1: 6 colours (3 on Board), Mixed seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band; confirmed 0%, 5 points from the band
  - try 2: 6 colours (3 on Board), ManySmall seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (3 on Board), FewLarge seed 1, Slots 5, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (3 on Board), Mixed seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (3 on Board), ManySmall seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (3 on Board), FewLarge seed 1, Slots 4, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (3 on Board), Mixed seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (3 on Board), Mixed seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 1 links, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 6 colours (3 on Board), Mixed seed 1, Slots 3, 2 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 14: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 2 links, 6 Shooters, mistake loss 25%, 5 points from the band
  - try 15: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 2 links, 0 Shooters, not built: Only 1 disjoint pairs of same-row neighbours fit this queue; 2 were requested.
  - try 16: 5 colours (3 on Board), Mixed seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 5 colours (3 on Board), ManySmall seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 5 colours (3 on Board), FewLarge seed 1, Slots 5, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 5 colours (3 on Board), Mixed seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 5 colours (3 on Board), ManySmall seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 5 colours (3 on Board), FewLarge seed 1, Slots 4, 4 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 5 colours (3 on Board), Mixed seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 5 colours (3 on Board), ManySmall seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 5 colours (3 on Board), FewLarge seed 1, Slots 3, 4 Shooters, mistake loss 0%, 5 points from the band

## sailboat.png

![source](images/img_sailboat_source.png) ![board](images/img_sailboat_board.png)

- Verdict: In band: mistake loss 5% with 20 seeds, 12% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_sailboat.json, Board 20x20, 5 colours.
- Colours: yellow #FDD835, blue #1E88E5, cyan #4FD8F0, red #E53935, white #F5F5F5.
- Cells removed by rounding: yellow 70 cells, 2 removed; brown 0 cells, 0 removed; blue 30 cells, 4 removed; cyan 20 cells, 4 removed; red 20 cells, 5 removed; white 10 cells, 5 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 670742 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 170 foreground cells.
  - 3 Palette (6 asked, on 16360 pixels): 6 clusters, sizes 4455/4379/2628/2589/1203/1106, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: nothing.
  - 4 Cells by pixel vote: 6 of 6 clusters kept a cell, cells 67/3/35/25/23/17. Dark: 178738 pixels, 95.2% thin (runs of at most 62 pixels); outlines merged, 51 cells where the outline had the largest area; 1 dark details, 0 given a cell.
  - 5 Master mapping: yellow #FDD835 (0.053), brown #8D6E63 (0.360, dark: preferred entry), blue #1E88E5 (0.110), cyan #4FD8F0 (0.040), red #E53935 (0.041), white #F5F5F5 (0.020), total 0.624; excluded near the panel: navy, black.
  - 6 Cleanup: 6 cells changed, 5 islands merged, 0 specks removed, 1 passes.
  - 6b Small dark colours: 4 cells kept in another colour, 0 lost. Rounding: yellow 70 cells, 2 removed; brown 0 cells, 0 removed; blue 30 cells, 4 removed; cyan 20 cells, 4 removed; red 20 cells, 5 removed; white 10 cells, 5 removed.
- Tries:
  - try 1: 6 colours (5 on Board), Mixed seed 1, Slots 5, 11 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (5 on Board), ManySmall seed 1, Slots 5, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (5 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (5 on Board), Mixed seed 1, Slots 4, 11 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (5 on Board), ManySmall seed 1, Slots 4, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (5 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (5 on Board), Mixed seed 1, Slots 3, 11 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 5%, in band; confirmed 4%, 1 points from the band
  - try 10: 6 colours (5 on Board), Mixed seed 1, Slots 3, 1 links, 11 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (5 on Board), ManySmall seed 1, Slots 3, 1 links, 13 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (5 on Board), FewLarge seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 5%, in band; confirmed 12%, in band

## sailboat_white_sails.png

![source](images/img_sailboat_white_sails_source.png) ![board](images/img_sailboat_white_sails_board.png)

- Verdict: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 2 colours, Mixed seed 1, 5 Shooters, Trays 5, Slots 5.
- Level: levels/img_sailboat_white_sails.json, Board 20x20, 2 colours.
- Colours: blue #1E88E5, cyan #4FD8F0.
- Cells removed by rounding: blue 70 cells, 1 removed; cyan 10 cells, 6 removed; red 0 cells, 0 removed, 8 merged into the background (its nearest neighbouring colour); white 0 cells, 0 removed.
- WARNING SubjectEatenByBackground: 241525 removed pixels are more than 0.015 from the background colour, 59.2% of the 407860 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- 6 colours: REFUSED TooNoisy: 11 cells in islands below 3 cells, 11.2% of the foreground, at most 11.0% allowed. The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 407860 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 98 foreground cells.
  - 3 Palette (5 asked, on 16315 pixels): 4 clusters, sizes 9200/3213/2810/1092, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: a second blue shade (0.064 from blue, 2452 px) joined blue.
  - 4 Cells by pixel vote: 4 of 4 clusters kept a cell, cells 66/18/10/4. No dark cluster.
  - 5 Master mapping: blue #1E88E5 (0.134), cyan #4FD8F0 (0.102), red #E53935 (0.088), white #F5F5F5 (0.012), total 0.336; excluded near the panel: navy, black.
  - 6 Cleanup: 10 cells changed, 6 islands merged, 2 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: blue 70 cells, 1 removed; cyan 10 cells, 6 removed; red 0 cells, 0 removed, 8 merged into the background (its nearest neighbouring colour); white 0 cells, 0 removed.
- Tries:
  - 6 colours refused: TooNoisy: 11 cells in islands below 3 cells, 11.2% of the foreground, at most 11.0% allowed.
  - try 1: 5 colours (2 on Board), Mixed seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band; confirmed 0%, 5 points from the band
  - try 2: 5 colours (2 on Board), ManySmall seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 5 colours (2 on Board), FewLarge seed 1, Slots 5, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 5 colours (2 on Board), Mixed seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 5 colours (2 on Board), ManySmall seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 5 colours (2 on Board), FewLarge seed 1, Slots 4, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 5 colours (2 on Board), Mixed seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 5 colours (2 on Board), ManySmall seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 5 colours (2 on Board), FewLarge seed 1, Slots 3, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 5 colours (2 on Board), Mixed seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 5 colours (2 on Board), ManySmall seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 5 colours (2 on Board), FewLarge seed 1, Slots 3, 1 links, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 5 colours (2 on Board), Mixed seed 1, Slots 3, 2 links, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 14: 5 colours (2 on Board), ManySmall seed 1, Slots 3, 2 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 15: 5 colours (2 on Board), FewLarge seed 1, Slots 3, 2 links, 0 Shooters, not built: Only 1 disjoint pairs of same-row neighbours fit this queue; 2 were requested.
  - try 16: 4 colours (2 on Board), Mixed seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 4 colours (2 on Board), ManySmall seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 4 colours (2 on Board), FewLarge seed 1, Slots 5, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 4 colours (2 on Board), Mixed seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 4 colours (2 on Board), ManySmall seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 4 colours (2 on Board), FewLarge seed 1, Slots 4, 3 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 4 colours (2 on Board), Mixed seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 4 colours (2 on Board), ManySmall seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 4 colours (2 on Board), FewLarge seed 1, Slots 3, 3 Shooters, mistake loss 0%, 5 points from the band

## strawberry.png

![source](images/img_strawberry_source.png) ![board](images/img_strawberry_board.png)

- Verdict: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 2 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 5.
- Level: levels/img_strawberry.json, Board 20x20, 2 colours.
- Colours: red #E53935, green #43A047.
- Cells removed by rounding: red 140 cells, 5 removed; green 60 cells, 5 removed; yellow 0 cells, 0 removed.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 824396 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 210 foreground cells.
  - 3 Palette (6 asked, on 16165 pixels): 3 clusters, sizes 9942/4825/1398, 4 iterations (Converged), restart 2.
  - 3b Merged before mapping: a second green shade (0.182 from green, 544 px) joined green; a second brown shade (0.104 from brown, 12 px) joined brown; a colour 0.214 from its nearest entry brown (841 px) joined green.
  - 4 Cells by pixel vote: 3 of 3 clusters kept a cell, cells 132/65/13. No dark cluster.
  - 5 Master mapping: red #E53935 (0.041), green #43A047 (0.056), yellow #FDD835 (0.013), total 0.109; excluded near the panel: navy, black.
  - 6 Cleanup: 13 cells changed, 13 islands merged, 0 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: red 140 cells, 5 removed; green 60 cells, 5 removed; yellow 0 cells, 0 removed.
- Tries:
  - try 1: 6 colours (2 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band; confirmed 0%, 5 points from the band
  - try 2: 6 colours (2 on Board), ManySmall seed 1, Slots 5, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (2 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (2 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (2 on Board), ManySmall seed 1, Slots 4, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (2 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (2 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (2 on Board), ManySmall seed 1, Slots 3, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (2 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (2 on Board), Mixed seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (2 on Board), ManySmall seed 1, Slots 3, 1 links, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (2 on Board), FewLarge seed 1, Slots 3, 1 links, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 13: 6 colours (2 on Board), Mixed seed 1, Slots 3, 2 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 14: 6 colours (2 on Board), ManySmall seed 1, Slots 3, 2 links, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 15: 6 colours (2 on Board), FewLarge seed 1, Slots 3, 2 links, 6 Shooters, mistake loss 45%, 25 points from the band
  - try 16: 5 colours (2 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 17: 5 colours (2 on Board), ManySmall seed 1, Slots 5, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 18: 5 colours (2 on Board), FewLarge seed 1, Slots 5, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 19: 5 colours (2 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 20: 5 colours (2 on Board), ManySmall seed 1, Slots 4, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 21: 5 colours (2 on Board), FewLarge seed 1, Slots 4, 6 Shooters, mistake loss 0%, 5 points from the band
  - try 22: 5 colours (2 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 23: 5 colours (2 on Board), ManySmall seed 1, Slots 3, 15 Shooters, mistake loss 0%, 5 points from the band
  - try 24: 5 colours (2 on Board), FewLarge seed 1, Slots 3, 6 Shooters, mistake loss 0%, 5 points from the band

## watercolor_bouquet.png

![source](images/img_watercolor_bouquet_source.png)

- Verdict: Refused.
- WARNING SubjectEatenByBackground: 410520 removed pixels are more than 0.015 from the background colour, 54.7% of the 750366 foreground pixels, warning above 5.0%. Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.
- 6 colours: REFUSED TooNoisy: 41 cells in islands below 3 cells, 22.1% of the foreground, at most 11.0% allowed. The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board.
- 5 colours: REFUSED TooNoisy: 42 cells in islands below 3 cells, 22.7% of the foreground, at most 11.0% allowed. The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board.
- 4 colours: REFUSED TooNoisy: 41 cells in islands below 3 cells, 22.1% of the foreground, at most 11.0% allowed. The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board.
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 750366 foreground pixels of 1572516, edge dominance 99.5%; Board 20x20 (aspect error 0.0%), 185 foreground cells.
  - 3 Palette (4 asked, on 16313 pixels): 3 clusters, sizes 8971/6030/1312, 42 iterations (Converged), restart 1.
  - 3b Merged before mapping: a second grey shade (0.065 from grey, 3466 px) joined grey.
  - 4 Cells by pixel vote: 3 of 3 clusters kept a cell, cells 130/53/2. No dark cluster.
  - 5 Master mapping: grey #9E9E9E (0.074), beige #F3D9A4 (0.060), brown #8D6E63 (0.078), total 0.212; excluded near the panel: navy, black.
  - 6 Cleanup: 18 cells changed, 14 islands merged, 2 specks removed, 1 passes.
  - 6b Small dark colours: 0 cells kept in another colour, 0 lost. Rounding: grey 140 cells, 4 removed; beige 30 cells, 9 removed; brown 0 cells, 0 removed.
- Tries:
  - 6 colours refused: TooNoisy: 41 cells in islands below 3 cells, 22.1% of the foreground, at most 11.0% allowed.
  - 5 colours refused: TooNoisy: 42 cells in islands below 3 cells, 22.7% of the foreground, at most 11.0% allowed.
  - 4 colours refused: TooNoisy: 41 cells in islands below 3 cells, 22.1% of the foreground, at most 11.0% allowed.

## whale.png

![source](images/img_whale_source.png) ![board](images/img_whale_board.png)

- Verdict: In band: mistake loss 10% with 20 seeds, 8% with 50 seeds; Normal band 5-20%; try 12, 3 colours, FewLarge seed 1, 5 Shooters, Trays 5, Slots 3, 1 links.
- Level: levels/img_whale.json, Board 20x20, 3 colours.
- Colours: blue #1E88E5, white #F5F5F5, cyan #4FD8F0.
- Cells removed by rounding: blue 120 cells, 0 removed; white 30 cells, 4 removed; cyan 10 cells, 9 removed; brown 0 cells, 0 removed; pink 0 cells, 0 removed, 3 merged into cyan (its nearest neighbouring colour).
- Steps:
  - 1 Alpha: 1254x1254 pixels, 0 transparent.
  - 2 Background (on pixels): Flood, 686033 foreground pixels of 1572516, edge dominance 100.0%; Board 20x20 (aspect error 0.0%), 174 foreground cells.
  - 3 Palette (6 asked, on 16335 pixels): 5 clusters, sizes 11623/2396/1566/535/215, 4 iterations (Converged), restart 1.
  - 3b Merged before mapping: a second blue shade (0.138 from blue, 1637 px) joined blue.
  - 4 Cells by pixel vote: 5 of 5 clusters kept a cell, cells 124/30/13/4/3. Dark: 23013 pixels, 36.0% thin (runs of at most 62 pixels); outlines merged, 2 cells where the outline had the largest area; 3 dark details, 1 given a cell.
  - 5 Master mapping: blue #1E88E5 (0.071), white #F5F5F5 (0.029), cyan #4FD8F0 (0.087), brown #8D6E63 (0.361, dark: preferred entry), pink #F063B0 (0.071), total 0.619; excluded near the panel: navy, black.
  - 6 Cleanup: 5 cells changed, 3 islands merged, 1 specks removed, 1 passes.
  - 6b Small dark colours: 4 cells kept in another colour, 0 lost. Rounding: blue 120 cells, 0 removed; white 30 cells, 4 removed; cyan 10 cells, 9 removed; brown 0 cells, 0 removed; pink 0 cells, 0 removed, 3 merged into cyan (its nearest neighbouring colour).
- Tries:
  - try 1: 6 colours (3 on Board), Mixed seed 1, Slots 5, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 2: 6 colours (3 on Board), ManySmall seed 1, Slots 5, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 3: 6 colours (3 on Board), FewLarge seed 1, Slots 5, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 4: 6 colours (3 on Board), Mixed seed 1, Slots 4, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 5: 6 colours (3 on Board), ManySmall seed 1, Slots 4, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 6: 6 colours (3 on Board), FewLarge seed 1, Slots 4, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 7: 6 colours (3 on Board), Mixed seed 1, Slots 3, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 8: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 9: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 5 Shooters, mistake loss 0%, 5 points from the band
  - try 10: 6 colours (3 on Board), Mixed seed 1, Slots 3, 1 links, 8 Shooters, mistake loss 0%, 5 points from the band
  - try 11: 6 colours (3 on Board), ManySmall seed 1, Slots 3, 1 links, 12 Shooters, mistake loss 0%, 5 points from the band
  - try 12: 6 colours (3 on Board), FewLarge seed 1, Slots 3, 1 links, 5 Shooters, mistake loss 10%, in band; confirmed 8%, in band

## Summary

- balloon.png: Closest: mistake loss 5% with 20 seeds, 2% with 50 seeds; Normal band 5-20%; try 13, 3 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 3, 2 links.
- cactus.png: In band: mistake loss 10% with 20 seeds, 8% with 50 seeds; Normal band 5-20%; try 12, 3 colours, FewLarge seed 1, 5 Shooters, Trays 5, Slots 3, 1 links.
- cat.png: Closest: mistake loss 5% with 20 seeds, 4% with 50 seeds; Normal band 5-20%; try 10, 4 colours, Mixed seed 1, 12 Shooters, Trays 5, Slots 3, 1 links.
- cupcake.png: In band: mistake loss 10% with 20 seeds, 14% with 50 seeds; Normal band 5-20%; try 13, 4 colours, Mixed seed 1, 10 Shooters, Trays 5, Slots 3, 2 links.
- lighthouse.png: In band: mistake loss 15% with 20 seeds, 20% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- lighthouse_blue_bands.png: In band: mistake loss 5% with 20 seeds, 12% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- lighthouse_white_bands.png: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 4 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 5.
- mountain_lake.png: Refused.
- mushroom.png: In band: mistake loss 15% with 20 seeds, 16% with 50 seeds; Normal band 5-20%; try 13, 3 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 3, 2 links.
- rocket_white_body.png: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 3 colours, Mixed seed 1, 6 Shooters, Trays 5, Slots 5.
- sailboat.png: In band: mistake loss 5% with 20 seeds, 12% with 50 seeds; Normal band 5-20%; try 12, 5 colours, FewLarge seed 1, 6 Shooters, Trays 5, Slots 3, 1 links.
- sailboat_white_sails.png: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 2 colours, Mixed seed 1, 5 Shooters, Trays 5, Slots 5.
- strawberry.png: Closest: mistake loss 0% with 20 seeds, 0% with 50 seeds; Normal band 5-20%; try 1, 2 colours, Mixed seed 1, 8 Shooters, Trays 5, Slots 5.
- watercolor_bouquet.png: Refused.
- whale.png: In band: mistake loss 10% with 20 seeds, 8% with 50 seeds; Normal band 5-20%; try 12, 3 colours, FewLarge seed 1, 5 Shooters, Trays 5, Slots 3, 1 links.
