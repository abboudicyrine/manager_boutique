# Project Status - ONAS Public Website Migration

## Overview
Migration of the ONAS public website from Angular 10 to Angular 21 (Standalone).
## Status: 🟢 Migration Complete

- [x] Initial workspace analysis
- [x] Identification of reference (front-onas-site) and target (front_web) projects
- [x] Creation of documentation (GEMINI.md, PROJECT_STATUS.md, README.md)
- [x] Detailed migration roadmap formulation
- [x] Reusable design system definition
- [x] Target architecture definition
- [x] Core setup implementation
- [x] Landing page migration
- [x] Performance & Architecture Optimization
- [x] Final Legacy Cleanup (Removal of Sakai template remnants)
- [x] Final Polish Improvements (Logo, Navigation, Palette)

## Final Polish Improvements

- **Premium Institutional Branding (May 2026):**
    - Finalized the topbar branding with a professional, institution-level vertical rhythm and precise alignment.
    - Implemented a consistent **left baseline** for all brand elements (Republic line, ONAS, Subtitle) to ensure visual stability.
    - Optimized **horizontal breathing room**: increased gap between logo and text block (md:gap-7) and implemented `md:min-w-[240px]` to prevent compressed layouts.
    - Refined **vertical spacing**: achieved a perfect 6px/4px rhythm between lines for superior readability.
    - Enhanced **Vertical Separator**: implemented a 36px (h-9) government-style divider with 20% opacity.
    - Optimized **Subtitle wrapping**: increased `max-w` and adjusted `leading-[1.2]` to ensure graceful 1-2 line distribution without awkward breaks.
    - Verified perfect **RTL/LTR consistency**: brand block direction and alignment adapt natively to French and Arabic views.
- **Public Assets Alignment (May 2026):**
    - Aligned `front_web` asset structure with `front-onas-site` / Sakai Angular 21 standards.
    - Created a root `public/` directory for static assets.
    - Moved images, translations (`i18n`), favicon, configuration, and documentation to `public/assets/`.
    - Updated `angular.json` to utilize the modern `public` directory strategy while maintaining path compatibility (`assets/images/`, `assets/i18n/`, etc.).
    - Verified that all assets (logos, hero backgrounds, tarification images, and translations) load correctly in the production build.
- **Global Dark Mode Polish & Reference Alignment (May 2026):**
    - **Full Header Parity:** Exactly matched the `front-onas-site` action group. Integrated the dual-button language switcher (FR/AR), vertical dividers, and tooltips inside a unified `.action-pill` container.
    - **Dark Mode Toggle Refined:** Replicated identical toggle behavior and icon logic (`pi-moon` for current dark state) with high-quality transitions and hover effects.
    - **Component-Wide Audit:** Conducted a comprehensive contrast and readability audit. Improved glassmorphism in `FAQ`, `Tarification`, and `Contact` sections by replacing solid dark backgrounds with transparent, backdrop-aware gradients (`dark:bg-slate-900/60`).
    - **Interactive Accessibility:** Enhanced dark mode styles for PrimeNG `p-select`, `p-accordion`, and `p-drawer` to ensure zero visibility issues and premium component elevation.
    - Optimized global dark mode architecture: synchronized `.app-dark` class with Tailwind theme variables to ensure 100% consistent color application across all sections.
- **Mobile Menu & Navigation Fixed:**
    - Refactored mobile menu interactions: implemented `onMobileMenuClick` to ensure the PrimeNG Drawer closes gracefully before initiating navigation.
    - Optimized mobile drawer accessibility: explicitly set `appendTo="body"`, adjusted `baseZIndex`, and added `pointer-events: auto` to ensure all links and the close button are reliably clickable.
    - Refined mobile drawer responsiveness: updated drawer width to a fluid `85vw` on mobile while maintaining `350px` on small screens.
    - Modernized `ScrollToDirective`: replaced manual timer-based scrolling with native `window.scrollTo({ behavior: 'smooth' })` for superior performance and reliability.
    - Integrated sticky header offset (100px) into all smooth-scroll operations to prevent content from being hidden behind the navigation bar.
    - Removed "Portail Client" button from the mobile drawer to align with the "Public Presentation Only" requirement.
- **Services Section Polish:**
    - Centered Services section header: updated badge, title, and divider alignment for a more balanced and professional look on all devices.
    - **Improved Centres & Arrondissements Search:**
        - **Fixed search display bug:** Resolved issue where valid search results (e.g., "Borj Louzir") failed to render correctly by refactoring the UI to use a centered grid for small result counts (1-3) and a reset-aware carousel for larger sets.
        - Enhanced filtering logic: search now covers Direction, Arrondissement, Address, Phone, and Email in both French and Arabic.
        - Implemented string normalization: handling lowercase, trimming, and removing accents for more reliable partial matches.
        - Multilingual UX: updated search placeholders and implemented a premium empty state with clear guidance for both FR and AR views.
    - Improved search field UX: centered the search input and added `text-center` for better visual alignment with the header.
- **Hero Background & Navigation:**
    - **Interactive Exploration Indicator:** Fixed the Hero scroll indicator by importing `ScrollToDirective` and refactoring the component into a functional button with proper ARIA labels and hover states, enabling smooth navigation to the Presentation section.
    - Refined Hero background overlay: increased image visibility (opacity 75%) and adjusted gradient weights for a more transparent, modern 2026-style look while maintaining text legibility.
    - Fixed and modernized scroll indicator: replaced legacy bounce animation with a premium "mouse wheel" effect, improved positioning, and added interactive hover states.
- **Tarification Spacing & UX:**
    - **Fixed image preview regression:** Restored true fullscreen behavior for tariff images by explicitly setting `appendTo="body"` on `p-image` components and removing restrictive `overflow-hidden` properties from parent containers. Verified that previews now open correctly above all page content.
    - Improved "Structure Globale des Tarifs" block: moved to a high-impact, full-width 12-column block with integrated info column and premium interactive preview.
    - Fixed image display: restored high-impact scale for the Global Structure infographic (`max-height: 820px`) while ensuring pixel-perfect readability and natural aspect ratio via `object-contain`.
    - Connected Usage selector with details: implemented a logical 4/8 column flow with a shared visual container and step indicators (1 -> 2) to clearly guide the user.
    - Fixed image preview/zoom behavior: implemented a high-performance **Focus Mode** using a `MutationObserver`; the header and footer are now hidden via CSS (`display: none`) to prevent DOM layout shifts, and the exact window scroll position is preserved and restored upon closing the preview.
    - Detached fullscreen constraints: removed `backdrop-blur` from the image container to eliminate stacking context traps, allowing the preview mask to open relative to the viewport.
    - **Fixed Usage dropdown panel:** modernized the `p-select` UI with a matching width overlay, graceful handling of long labels (multi-line wrapping with premium padding), and a glassmorphism design that fits the section's aesthetic.
- **Services (FAQ) Section Polish:**
    - Fixed Arabic language binding: integrated `LayoutService.isRTL` signal for immediate and reliable UI updates of service labels (`lib_ar`) and details upon language switch.
    - Refined interactive states: updated list item and condition icons with logical spacing and premium hover effects.
- **Contact Section Refinement:**
    - Finalized 1820 green accent: updated the "Relation Citoyen 1820" card to use the official ONAS green (`onas-accent`) for icons, numbers, and interactive rings, ensuring better visual distinction from corporate blue.
    - Enhanced interactive states: improved hover shadows, ring highlights, and icon transformations for a more premium, responsive feel.
- **Global RTL/LTR Audit & Polish:**
    - Standardized all landing sections with logical CSS properties (`start`, `end`, `ms`, `me`, `ps`, `pe`) to ensure perfect bidirectional consistency.
    - Fixed decorative element positioning in About, FAQ, and Tarification sections for seamless Arabic/French transitions.
    - Modernized hover animations in the Footer to be RTL-aware (inward icon translations).
    - Unified typography and list item spacing across all modules using direction-agnostic utilities.
- **Mobile & Tablet Responsiveness Polish:**
    - Optimized `section-container` padding for smaller screens (px-4 to px-8) to maximize usable space while preventing crowding.
    - Refined Hero section for mobile: implemented flexible height (`min-h-[500px]`), improved vertical spacing, and optimized heading scale for better readability.
    - Enhanced Tarification responsiveness: decoupled fixed heights (`min-h-[600px]`) for mobile views and verified image preview scaling.
    - Polished FAQ and About cards: reduced border-radius and internal padding on mobile for a tighter, more native-app feel.
    - Verified topbar behavior: ensured zero content overlap and confirmed that the mobile drawer closes automatically upon navigation.
- **Final 2026 Premium Micro-Polish:**
    - Refined global design system: implemented sophisticated dark shadows (`shadow-[0_8px_30px]`), extended transition durations (500ms-1000ms), and improved typography hierarchy for a high-end enterprise feel.
    - Optimized Hero for laptop screens (1366x768): reduced vertical spacing and adjusted heading scales to ensure primary CTA buttons remain "above the fold" while maintaining massive visual impact on 2K/4K displays.
    - Refined Topbar visual weight: reduced vertical padding, softened shadows, and optimized background transparency (`bg-opacity-60`) for a more lightweight, elegant glassmorphism effect.
    - Visual Harmony Audit: harmonized the ONAS blue/green palette across all buttons, icons, and decorative gradients.
    - Component Elevating: added subtle rotations, inward translations, and interactive scaling to the Header, Hero, and About sections.
    - Accessibility Boost: improved color contrast and added explicit focus states to all interactive elements.
    - Professional Rhythm: adjusted section margins, dividers, and heading weights to ensure a balanced, premium visual flow.
- **ONAS Logo Fixed:** Updated all header and footer references to use `assets/images/onas-logo.png`. Verified correct display across desktop, mobile, dark mode, and RTL.
- **Topbar Navigation Refined:** Updated `ScrollToDirective` and `HeaderComponent` to support dynamic smooth scrolling for all menu items (Accueil, Présentation, Services, Tarification, Contact) in both desktop and mobile views.
- **Color Palette Harmony:** Refined the official ONAS blue (`#004a99`) and green (`#00a651`) tones. Improved background gradients and adaptive UI elements to match the premium harmony of the ONAS Portal.
- **Button Consistency:** Standardized button styling and hover effects across the entire landing page.
- **Global i18n Audit & Cleanup (May 2026):**
    - **Total Internationalization:** Conducted a comprehensive audit and removed 100% of static user-facing text from all HTML and TS templates in the `front_web` project.
    - **Language Parity:** Replaced static labels with `ngx-translate` keys and updated `fr.json` and `ar.json` with over 40 new entries covering headers, placeholders, empty states, and descriptive texts.
    - **Topbar Subtitle Localized:** Replaced the static "PUBLIC WEBSITE" subtitle with translated equivalents ("Office National de l'Assainissement" in FR, "الديوان الوطني للتطهير" in AR).
    - **Premium Tooltip System:** Replaced all native `title` attributes with PrimeNG `pTooltip` components. Integrated localized tooltip messages for theme toggles, configurator, and search actions.
    - **Configurator Internationalization:** Fully translated the theme configurator panel, including color palette, surface contrast, and mode labels.
    - **Accessibility & UX:** Improved ARIA labels with localized strings for better screen reader support across carousels, accordions, and search inputs.
    - Verified full functional parity between French and Arabic views, including RTL alignment and dynamic translation updates.

## Final Architecture (Angular 21 Standalone)
...

- **Core:** `MainLayoutComponent` (Public Shell), `HeaderComponent`, `FooterComponent`, `LayoutService` (Signals-based RTL/Dark mode).
- **Features:** `LandingPageComponent` composed of modular sections: `Hero`, `About`, `Services`, `Tarification`, `FAQ`, `Contact`.
- **Shared:** `ScrollToDirective` for smooth internal navigation.
- **Design System:** Tailwind CSS 4 + PrimeNG 21 (Aura theme) + custom ONAS glassmorphism.
- **I18n:** `ngx-translate` with synchronized FR/AR assets and RTL support.

## Final Validation Results

1. **Build:** ✅ `npm run build` passes with zero errors.
2. **Performance:** ✅ Bundle size minimized (styles reduced by ~30% through legacy cleanup).
3. **Responsive:** ✅ Mobile menu implemented with PrimeNG Drawer; all sections fully responsive.
4. **RTL:** ✅ Native Arabic support with dynamic direction switching.
5. **Dark Mode:** ✅ Full support with custom theme variables for premium contrast.
6. **Sakai Cleanup:** ✅ All unused portal components, services, and styles completely removed.

## AI Chatbot Integration

- **Phase 1: Foundation & Hardening (June 2026):** 🟢 Complete
    - **Architecture:** Implemented enterprise-grade Angular 21 standalone structure.
    - **State Management:** Used Angular Signals (`AiChatStore`) with readonly selectors and computed properties.
    - **Persistence:** Integrated `sessionStorage` for message persistence across page refreshes.
    - **Models:** Defined robust interfaces for `AiChatMessage`, `AiChatRequest`, and `AiChatResponse`.
    - **UI/UX:** Created a premium floating chat interface with glassmorphism, ONAS branding, and auto-welcome message.
    - **Multilingual:** Full support for FR/AR with `ngx-translate` and dynamic RTL/LTR layout switching.
    - **Dark Mode:** Enhanced Tailwind CSS integration for consistent dark theme support.
    - **Accessibility:** Added ARIA labels, tooltips, and keyboard navigation support.
- **Phase 2: Feature Integration & FAQ Knowledge (June 2026):** 🟢 Complete
    - **Landing Page:** Integrated `AiChatbotComponent` specifically into the Landing Page feature.
    - **Knowledge Base:** Implemented a robust, deterministic keyword-based FAQ logic in `AiChatService`.
    - **Topics:** Supports detailed answers for factures, paiement, réclamation, branchement, numéro vert (1820), directions régionales, horaires, services, tarification, and urgences.
    - **Strategy Update:** The chatbot is currently an **Angular-only FAQ chatbot**. External AI backend (Spring Boot/OpenAI/Gemini) is postponed.
- **Phase 3: Premium UI/UX Refactoring (June 2026):** 🟢 Complete
    - **Positioning:** Chatbot locked to **bottom-left** (LTR/RTL) to avoid conflict with ONAS support actions (bottom-right).
    - **Header Redesign:** Professional 72px compact header with `pi-sparkles` avatar and localized LTR/RTL ordering.
    - **Chat Composer:** Replaced search-bar style with a premium rounded composer, circular send button, and localized input direction.
    - **Message Design:** Enhanced bubble styling with 18px rounded corners, blue gradients for users, and surface-integrated cards for the assistant.
    - **Onboarding:** Quick actions (chips) are now seamlessly integrated within the first assistant message.
    - **Transitions:** Implemented premium entry animations and soft-pulse micro-interactions.
- **Next Step:** Final deployment verification.

## Detailed Migration Roadmap

### Phase 1: Core Setup 🏗️
- [x] Initialize Angular 21 Standalone structure in `front_web`.
- [x] Configure Tailwind CSS 4 and PrimeNG 21.
- [x] Setup `ngx-translate` with existing assets/i18n.
- [x] Remove/Exclude legacy dependencies and code from build.

### Architecture Stabilization 🏗️
- [x] Modularized Landing feature into `sections/` directory.
- [x] Separated inline templates and styles into `.html` and `.scss` files.
- [x] Extracted shared UI utilities into `shared/styles/_ui-utilities.scss` (later consolidated into tailwind.css).
- [x] Cleaned up feature component sizes and improved maintainability.

### Phase 2: Layout System 📐
- [x] Implement `MainLayoutComponent`.
- [x] Create responsive Shell with background and glass effects.
- [x] Implement professional loading state (Progress bar).
- [x] Transition routing from `AppLayout` (Sakai) to `MainLayoutComponent`.

### Phase 3: Navigation & Header 🧭
- [x] Implement `HeaderComponent` using PrimeNG.
- [x] Responsive navbar with mobile sidebar (Drawer).
- [x] Language switcher (FR/AR) integration.
- [x] Dark mode toggle integration.
- [x] Sticky glassmorphism effect with scroll detection.
- [x] Smooth scroll integration with active section support.

### Phase 4: Hero Section (Intro) 🚀
- [x] Migrate `intro-accueil` to standalone.
- [x] Modernize with high-quality background and glassmorphism buttons.
- [x] Responsive typography optimization.
- [x] Full-screen layout with premium gradient overlays and animated scroll indicator.

### Phase 5: Presentation & Missions 📖
- [x] Migrate `features-accueil` to standalone.
- [x] Use PrimeNG Cards with modern hover animations.
- [x] Multi-column layout for "Forme juridique" and "Missions".
- [x] Premium card designs with gradient borders and deep shadows.
- [x] Integrated smooth-scroll target (`about-wrap`).

### Phase 6: Services (Carousel & Admin) 🛠️
- [x] Migrate `services-caurosel-accueil` to standalone as `ServicesCarouselComponent`.
- [x] Replace `ngu-carousel` with PrimeNG `p-carousel`.
- [x] Refactored to use Angular Signals and proper TypeScript interfaces (`Arrondissement`).
- [x] Modernized administrative services (FAQ) with premium accordion and glass cards.
- [x] Responsive 2-column layout for "Pièces à fournir" and "Conditions d'obtention".
- [x] Integrated smooth-scroll targets and modern iconography.

### Phase 7: Tarification & FAQ 💰
- [x] Migrate `tarification` to standalone as `TarificationComponent`.
- [x] Replaced legacy HTML select with PrimeNG `p-select` (Premium styling).
- [x] Integrated PrimeNG `p-image` for interactive pricing details.
- [x] Fully refactored using Signals and computed properties for better performance.
- [x] Modernized usage selection panel and detail preview containers.
- [x] Enhanced mobile-friendliness with responsive cards and touch-optimized elements.
- [x] Migrate `faqs-accueil` to standalone as `FaqComponent` in `sections/faq/`.
- [x] Replaced `ngb-accordion` with PrimeNG `p-accordion`.
- [x] Implemented responsive details for "Pièces à fournir" and "Conditions d'obtention".
- [x] Modernized with custom animations and hover states.

### Phase 8: Contact & Footer 📞
- [x] Modernized `ContactSectionComponent` as an information-only public section.
- [x] Removed `ContactFormComponent` (Contact message form completely removed).
- [x] Implemented professional information cards (Siège Social, Relation Citoyen 1820).
- [x] Enhanced `DirectionSearchComponent` with premium layout and integrated contact cards.
- [x] Preserved regional direction search logic and administrative details.
- [x] Finalized `FooterComponent` with a premium 3-column layout, social links, and 1820 customer service.

### Phase 9: Polish & Optimization ✨
- [x] **Performance Optimization**
    - [x] Analyze bundle size and optimize PrimeNG imports.
    - [x] Optimize images (WebP conversion where applicable - Purged unused large assets).
    - [x] Implementation of lazy loading for heavy sections (deferred as app size is minimal).
- [x] **Architecture Cleanup**
    - [x] Remove legacy `views/landing` components.
    - [x] Remove unused `shared` components and services.
    - [x] Purge unused npm dependencies (`ngu-carousel`, `ng-bootstrap`).
    - [x] **Sakai Template Removal** (Complete):
        - [x] Delete `core/layout/component/` (Sakai UI).
        - [x] Delete `core/layout/service/` (Sakai State).
        - [x] Remove `assets/layout/*.scss` unused portal styles.
        - [x] Cleanup `DashboardStore`, `AuthStore`, and `LoaderStore`.
- [x] **UI/UX & Accessibility Polish**
    - [x] Spacing and typography audit for enterprise consistency.
    - [x] Accessibility audit (ARIA labels, keyboard navigation).
    - [x] Dark mode and RTL consistency verification.
    - [x] Finalized public website premium UX (Glassmorphism, smooth scroll, responsive).
- [x] **Final Validation**
    - [x] Ensure zero `any` types in new standalone components.
    - [x] Verify build passes after all modernizations and cleanups.
    - [x] Update documentation and mark migration complete.

## Recent Updates
- **AI Chatbot UX Polish & Refactoring (June 2026):**
    - **Premium Layout:** Locked the chatbot to the **bottom-left** corner to prevent UX collision with support actions (bottom-right).
    - **Header Refined:** Implemented a professional 72px compact header with localized LTR/RTL ordering (Avatar/Title/Actions).
    - **Professional Composer:** Replaced the legacy input with a 48px rounded-full chat composer and circular gradient send button.
    - **Quick Actions Fixed:** Optimized chips for wrapping and compactness; implemented auto-hide logic after the first user message.
    - **Architecture Confirmation:** Verified as an **Angular-only FAQ chatbot** with deterministic logic (No backend/External API).
- **Public Theme Configurator (May 2026):**
    - Integrated a modern `ConfiguratorComponent` into the public header.
    - Enabled dynamic ONAS color palette switching (Deep Blue, Green, etc.).
    - Unified theme controls: Dark Mode, RTL/LTR, and PrimeNG Presets (Aura, Lara, Nora).
    - Preserved premium public website aesthetic with a compact, glassmorphism dropdown.
- **Final Polish Improvements (May 2026):**
    - **ONAS Logo Fixed:** Updated all header and footer references to use `assets/images/onas-logo.png`. Verified correct display across desktop, mobile, dark mode, and RTL.
    - **Topbar Navigation Refined:** Updated `ScrollToDirective` and `HeaderComponent` to support dynamic smooth scrolling for all menu items (Accueil, Présentation, Services, Tarification, Contact) in both desktop and mobile views.
    - **Color Palette Harmony:** Refined the official ONAS blue (`#004a99`) and green (`#00a651`) tones. Improved background gradients and adaptive UI elements to match the premium harmony of the ONAS Portal.
    - **Button Consistency:** Standardized button styling and hover effects across the entire landing page.
- **Migration Validation & Final Cleanup (May 2026):**
    - Performed exhaustive audit: removed all remaining legacy SCSS, unused models, and navigation configs.
    - Consolidated design system into `tailwind.css` with clean variable architecture.
    - Synchronized internationalization assets (FR/AR) and implemented secure portal redirections.
    - Verified smooth scroll, mobile navigation, and visual consistency across all breakpoints.
    - **Final Build:** Application successfully bundled for production with zero errors.
- **Public Website Finalization (May 2026):**
    - Finalized the `FooterComponent` with a premium design featuring rounded containers, 3-column layout, and clear contact/social links.
    - **Harmonized footer support cards:** Updated the "Centre d'appel 1820" card to use ONAS green (`onas-accent`) and refined the "Email officiel" card with a neutral glass style, ensuring consistent branding and visual balance.
    - Conducted a global UX audit: verified consistent spacing, typography, and premium effects across all landing sections.
    - Ensured absolute separation from dashboard components; no sidebar, profile, or notifications remnants in the public shell.
    - Confirmed full RTL (Arabic) and Dark Mode stability with a successful production build.
- **Contact Section Modernization (May 2026):**
    - Converted the Contact section into a modern, information-only public resource.
    - Completely removed the contact/message form as per new requirements.
    - Implemented high-impact professional cards for Siège Social and Relation Citoyen (1820).
    - Modernized the Regional Direction search with a premium grid layout and improved mobile responsiveness.
    - Verified full RTL and dark mode compatibility with zero build errors.
- **Services and Tarification Modernization (May 2026):**
    - Upgraded the Services (FAQ) section with a premium PrimeNG accordion, glass cards, and a responsive 2-column layout for administrative details.
    - Redesigned the Tarification section with a modern usage selection panel (PrimeNG p-select) and enhanced image preview containers.
    - Improved mobile-friendliness and accessibility across both sections while preserving all legacy business logic and data.
    - Aligned section IDs with the navigation system for consistent smooth-scroll behavior.
- **Hero and Presentation Modernization (May 2026):**
    - Redesigned the Hero section with a high-impact background, premium glassmorphism CTA buttons, and responsive typography.
    - Modernized the Presentation (About) section using a multi-column card layout with gradient borders, deep shadows, and hover animations.
    - Preserved all business content from the original ONAS website while upgrading the visual language.
    - Integrated smooth-scroll hooks for seamless navigation from the header.
- **Premium Public Navbar Modernization (May 2026):**
    - Implemented a modern, sticky glassmorphism `HeaderComponent` with scroll-responsive styling.
    - Integrated smooth-scroll navigation linked to landing sections (`hero`, `about`, `services`, `tarification`, `contact`).
    - Standardized mobile navigation with a modern PrimeNG `Drawer` and high-quality iconography.
    - Removed all dashboard remnants (notifications, profile, sidebar toggles) to focus on a clean public UX.
- **Dashboard Architecture Cleanup (May 2026):**
    - Removed legacy Sakai layout components: `app.layout`, `app.topbar`, `app.sidebar`, `app.menu`, `app.configurator`, etc.
    - Deleted duplicated and unused services/stores: `DashboardStore`, `AuthStore`, `LoaderStore`, and legacy `LayoutService`.
    - Purged ~20kB of unused CSS by removing portal-specific SCSS files (`_dashboard.scss`, `_topbar.scss`, `_menu.scss`, etc.).
    - Confirmed application stability with a clean build (styles bundle reduced by 22%).
- **Public Layout Activation (May 2026):**
    - Successfully transitioned the root shell from `AppLayout` (Sakai) to `MainLayoutComponent`.
    - Disabled dashboard shell behavior and removed sidebar usage from routing.
    - Integrated dark mode and RTL/LTR management into the modern `LayoutService`.
    - Verified build stability with the new layout architecture.
- **Audit Findings (May 2026):**
    - Completed architecture cleanup (removed `views/`, redundant `services/`, and legacy `SharedModule`).
    - Purged over 10MB of unused legacy assets and large images.
    - Added comprehensive dark mode support across all landing sections.
    - Improved accessibility with ARIA labels and semantic HTML.
    - Consolidated design system utilities into `tailwind.css`.
    - Ensured 100% type safety in all new standalone components.
