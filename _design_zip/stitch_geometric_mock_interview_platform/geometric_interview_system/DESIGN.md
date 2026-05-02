---
name: Geometric Interview System
colors:
  surface: '#fef7ff'
  surface-dim: '#ded7e4'
  surface-bright: '#fef7ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f8f1fe'
  surface-container: '#f3ebf8'
  surface-container-high: '#ede5f3'
  surface-container-highest: '#e7e0ed'
  on-surface: '#1d1a23'
  on-surface-variant: '#494454'
  inverse-surface: '#322f39'
  inverse-on-surface: '#f5eefb'
  outline: '#7b7486'
  outline-variant: '#cbc3d7'
  surface-tint: '#6d3bd7'
  primary: '#6b38d4'
  on-primary: '#ffffff'
  primary-container: '#8455ef'
  on-primary-container: '#fffbff'
  inverse-primary: '#d0bcff'
  secondary: '#a43073'
  on-secondary: '#ffffff'
  secondary-container: '#fc79bd'
  on-secondary-container: '#76014e'
  tertiary: '#855000'
  on-tertiary: '#ffffff'
  tertiary-container: '#a76500'
  on-tertiary-container: '#fffbff'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#e9ddff'
  primary-fixed-dim: '#d0bcff'
  on-primary-fixed: '#23005c'
  on-primary-fixed-variant: '#5516be'
  secondary-fixed: '#ffd8e7'
  secondary-fixed-dim: '#ffafd3'
  on-secondary-fixed: '#3d0026'
  on-secondary-fixed-variant: '#85145a'
  tertiary-fixed: '#ffdcbb'
  tertiary-fixed-dim: '#ffb869'
  on-tertiary-fixed: '#2c1700'
  on-tertiary-fixed-variant: '#673d00'
  background: '#fef7ff'
  on-background: '#1d1a23'
  surface-variant: '#e7e0ed'
typography:
  display-xl:
    fontFamily: Outfit
    fontSize: 64px
    fontWeight: '800'
    lineHeight: '1.1'
    letterSpacing: -0.02em
  h1:
    fontFamily: Outfit
    fontSize: 48px
    fontWeight: '800'
    lineHeight: '1.2'
  h2:
    fontFamily: Outfit
    fontSize: 32px
    fontWeight: '700'
    lineHeight: '1.3'
  h3:
    fontFamily: Outfit
    fontSize: 24px
    fontWeight: '700'
    lineHeight: '1.4'
  body-lg:
    fontFamily: Plus Jakarta Sans
    fontSize: 18px
    fontWeight: '500'
    lineHeight: '1.6'
  body-md:
    fontFamily: Plus Jakarta Sans
    fontSize: 16px
    fontWeight: '400'
    lineHeight: '1.6'
  label-bold:
    fontFamily: Plus Jakarta Sans
    fontSize: 14px
    fontWeight: '700'
    lineHeight: '1.2'
  button:
    fontFamily: Outfit
    fontSize: 18px
    fontWeight: '700'
    lineHeight: '1'
rounded:
  sm: 0.25rem
  DEFAULT: 0.5rem
  md: 0.75rem
  lg: 1rem
  xl: 1.5rem
  full: 9999px
spacing:
  base: 8px
  xs: 4px
  sm: 12px
  md: 24px
  lg: 48px
  xl: 80px
  gutter: 24px
  container-max: 1280px
---

## Brand & Style

This design system is built on a **Playful Geometric** aesthetic, merging the precision of high-stakes assessment with a tactile, high-energy visual language. The brand personality is encouraging, modern, and intentionally anti-corporate, designed to reduce the anxiety typically associated with mock interviews. 

The visual style draws from **Neo-Brutalism** and **Tactile Pop Art**, utilizing high-contrast outlines, flat planes of color, and physical metaphors like "hard shadows" to make the interface feel like a tangible workspace. Interactive elements are treated as physical toys; they should feel "squishy" and responsive, using bounce transitions and slight rotations to reward user engagement. The goal is to evoke a sense of optimism and confidence through bold shapes and a vibrant, warm color palette.

## Colors

The palette is anchored by a warm, paper-like cream background to prevent the clinical feel of pure white. The primary **Violet** serves as the functional driver for main actions and brand identity. **Pink** is used for secondary calls-to-action and celebratory moments. **Yellow** and **Green** are reserved for highlighting geometric accents, status indicators (like "Pass" or "Warning"), and pattern fills. 

Every interactive element is bound by a solid `#1E293B` border. This "ink-heavy" approach ensures high legibility and defines the playful, illustrative quality of the system. Gradients are strictly forbidden; use flat fills or dot/stripe patterns to create visual interest.

## Typography

The typographic hierarchy relies on the contrast between the bold, geometric nature of **Outfit** and the clean, approachable legibility of **Plus Jakarta Sans**. 

- **Headings:** Use Outfit ExtraBold for H1 and H2 to establish a strong, confident presence. H3 uses Bold for clarity.
- **Body:** Plus Jakarta Sans is used for all long-form content, providing a soft balance to the aggressive headings.
- **Micro-copy:** Labels and captions should use uppercase tracking for a distinct "industrial" look that still feels modern.
- **Ink-Trap Feel:** When using Violet or Pink backgrounds, ensure text is either white or the deep `#1E293B` for maximum punch.

## Layout & Spacing

The layout philosophy follows a **Rigid Grid with Organic Overlays**. Core content is structured within a 12-column fixed grid, but decorative elements (blobs and squiggles) are allowed to break the grid, floating behind or over the edges of containers to create depth.

Spacing is generous to maintain a "clean" feel despite the high-contrast elements. 
- **The 8px Rhythm:** All padding and margins are multiples of 8px.
- **Pattern Fills:** Use 8px-spaced dot grids for section backgrounds or card sidebars.
- **Margins:** Horizontal page margins are fixed at 48px for desktop, providing breathing room for decorative geometric shapes to occupy the "white space."

## Elevation & Depth

This system avoids soft, ambient shadows entirely. Depth is communicated through **Hard Shadows** and **Layered Fills**.

1.  **Hard Shadows:** Elements use a solid `#1E293B` shadow with a 4px (small) or 6px (large) offset. The shadow has 100% opacity and 0px blur. 
2.  **Stacking:** When an element is hovered, the shadow offset should decrease (e.g., from 6px to 2px) while the element itself "pushes" down, mimicking a physical button press.
3.  **Patterned Depth:** Secondary layers use dot or stripe patterns in a slightly darker tint of the background color to indicate they are "below" the primary interactive surface.

## Shapes

The shape language is a mix of strict geometry and organic play.
- **Corner Radii:** Buttons and cards use a standard 12px radius. Large containers (like video modules) use 24px. Smaller elements like tags or checkboxes use 8px.
- **Decorative Shapes:** Use perfect circles, equilateral triangles, and "wavy" squiggles as floating background elements. 
- **Outlines:** Every shape must have a 2px solid border in the Text color (#1E293B). 
- **Rotation:** To enhance the playful feel, rotate decorative elements by 3-6 degrees. On hover, interactive cards should slightly rotate (1-2 degrees) while scaling up.

## Components

### Buttons
Primary buttons are Violet with a White label, a 2px border, and a 4px hard shadow. On hover, the button shifts -2px horizontally and vertically, and the shadow grows to 6px. On click, the button "depresses" to the shadow level.

### Cards
Cards use a White or Yellow background with a 2px border and 6px hard shadow. Header sections within cards are separated by a 2px horizontal rule. 

### Inputs & Selects
Form fields use the Background color (#FFFDF5) with a 2px border. On focus, the border color changes to Violet and a 4px hard shadow appears behind the field.

### Chips/Tags
Pill-shaped (rounded-full) with Pink or Green backgrounds. Use Bold typography for the label. Tags do not require shadows unless they are filterable/interactive.

### Mock Interview Specifics
- **Timer:** A high-contrast Yellow box with a thick border and 4px shadow.
- **Feedback Blobs:** Use organic "blob" shapes for AI-generated feedback to distinguish them from the structured assessment data.
- **Progress Bars:** Thick 16px bars with 2px borders. The "filled" portion should use a diagonal stripe pattern.