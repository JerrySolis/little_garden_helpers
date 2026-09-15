/**
 * The whole asset pack's colour vocabulary. Nothing else in this tool is
 * allowed to write a hex code - if a sprite needs a new colour it gets a name
 * here first. That rule is the only reason sixty procedurally drawn sprites
 * read as one pack instead of sixty separate doodles.
 *
 * Chosen for children on tablets: saturated, warm, and high-contrast against
 * both the sky background and the soil. Every family is base / dark / light so
 * the two-tone shading in svg.mjs has something to reach for.
 */

export const INK = '#3A3226'; // the single outline colour, used by everything

export const C = {
  // --- earth -------------------------------------------------------------
  soil:       '#8B5E3C',
  soilDark:   '#6B462B',
  soilLight:  '#A97C50',
  soilDry:    '#B08356',

  // --- foliage -----------------------------------------------------------
  leaf:       '#6DBE45',
  leafDark:   '#4E9A32',
  leafLight:  '#96D66E',
  stem:       '#58A03A',
  stemDark:   '#3F7A28',

  // weeds are deliberately drab so they read as "not the crop"
  weed:       '#8FA23C',
  weedDark:   '#6E7E2A',

  // --- crops -------------------------------------------------------------
  tomato:     '#E5453A',
  tomatoDark: '#C22F2A',
  tomatoLight:'#F4756A',

  eggplant:     '#7B4FA8',
  eggplantDark: '#5C3782',
  eggplantLight:'#A077C9',

  pechay:      '#7FC24A',
  pechayStalk: '#EDF3D8',
  pechayStalkDark: '#CBD9A8',

  okra:        '#5FA83C',
  okraDark:    '#437D28',
  okraLight:   '#8ACB68',
  // The pod is deliberately a paler yellow-green than okra's own foliage.
  // Drawn in the leaf colour it vanished into the plant, which is fatal for a
  // sprite whose whole job is to say "this one is ready to pick".
  okraPod:     '#B7DB63',
  okraPodDark: '#8CB23C',

  // Per-crop foliage, so the four plants are told apart by leaf colour as well
  // as by what they carry. Named rather than inlined: the crop table is not
  // allowed to invent colours any more than a sprite is.
  foliageWarm:      '#6AAE52', // eggplant
  foliageWarmDark:  '#4C8A38',
  foliageWarmLight: '#8FCB74',
  stemWarm:         '#5E9440',
  stemWarmDark:     '#436E2B',

  foliageDeep:      '#357021', // okra - dark, to throw the pale pods forward
  foliageDeepDark:  '#245214',
  foliageDeepLight: '#5C9A3F',
  stemDeep:         '#2C5E1A',
  stemDeepDark:     '#1F4411',

  pechayDark:  '#5E9A31',
  pechayLight: '#A3D877',
  pechayStem:  '#6FAE3E',
  pechayStemDark: '#4E7C29',

  seed:       '#7A5A34',
  seedDark:   '#5C4326',
  seedLight:  '#9C7A4C',

  // --- people ------------------------------------------------------------
  // The garden helper. A warm brown, because the children this is made for are
  // Filipino and a pink default would be the wrong picture of them. Deliberately
  // NOT reused from the soil family: skin at #C98A5E next to tile_soil_path's
  // #A97C50 is the same hue at almost the same lightness, so a face drawn on the
  // walkway disappears - which is why the helper is placed on grass, not path.
  skin:       '#C98A5E',
  skinDark:   '#A96C46',
  // Dark warm brown rather than the ink colour: hair drawn *in* INK loses its
  // own outline and the head becomes one flat blob at tablet size.
  hair:       '#4A3A2C',

  // --- water -------------------------------------------------------------
  water:      '#4FA8E8',
  waterDark:  '#2E7FC4',
  waterLight: '#8FD0F5',

  // --- rewards -----------------------------------------------------------
  gold:       '#F7C93E',
  goldDark:   '#D9A415',
  goldLight:  '#FFE27A',
  ribbon:     '#E5453A',
  ribbonDark: '#C22F2A',

  // --- interface ---------------------------------------------------------
  cream:      '#FFF6E0',
  creamDark:  '#E8D9B5',
  white:      '#FFFFFF',
  correct:    '#5CB85C',
  correctDark:'#3F8F3F',
  wrong:      '#E5453A',
  wrongDark:  '#C22F2A',
  action:     '#F2A03D', // the "do it" button
  actionDark: '#CE7C1D',

  // The Unity splash-screen background. NOT a colour anything is drawn in -
  // it is the ground the splash logos are drawn *on*, named here because
  // preview-ui.mjs has to composite against it and this file is the only one
  // in the tool allowed a hex code.
  //
  // It mirrors ProjectSettings.asset's m_SplashScreenBackgroundColor
  // ({r: 0.137, g: 0.122, b: 0.125}). The two must move together: change the
  // Player Setting and this preview starts lying about what a child sees.
  //
  // Near-black, which is why studio_mark and app_mark both sit on their own
  // light plate. An INK (#3A3226) outline on this is 1.1:1 - invisible.
  splash:     '#231F20',

  // --- world -------------------------------------------------------------
  sky:        '#A9DDF2',
  skyDeep:    '#7FC9E8',
  cloud:      '#FFFFFF',
  cloudShade: '#DCEEF8',
  sun:        '#FFD84D',
  sunDark:    '#F5B72B',
  grass:      '#7CC456',
  grassDark:  '#5FA83C',
  hill:       '#8ED166',
  hillDark:   '#6DB544',
  wood:       '#C89B63',
  woodDark:   '#A67B47',
  pot:        '#D2764A',
  potDark:    '#AF5730',
  // A cool slate for the Loading wallpaper's lower band. Its luminance (0.424)
  // is chosen, not picked: it is the one value that sits at least 0.10 away
  // from every large fill the garden helper is drawn in - skin 0.314, her
  // watering can's metal 0.542, her hat's gold 0.619, her shirt's cream 0.926.
  // Grass, which the helper stood on before §6.7, is 0.444 - the same window,
  // which is why she read well there. See check-wallpaper.mjs rule R5.
  slate:      '#A3B0BA',
  metal:      '#B9C4CC',
  metalDark:  '#8D9BA6',
  // The shadow under a grey disc button (settings, sound off, locked).
  metalDeep:  '#6E7B84',
};
