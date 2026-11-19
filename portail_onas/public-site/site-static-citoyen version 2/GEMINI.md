# ONAS Public Website Migration - Architectural Guidelines

This project involves migrating the ONAS Public Website (static frontend) from Angular 10 to Angular 21, maintaining design consistency with the ONAS Portal.

## 🏗️ Target Architecture (Angular 21 Standalone)

The project follows a clean, standalone-first architecture:

```
src/
  app/
    core/               # Singleton services, guards, interceptors, layout
      layout/           # Main layout, header, footer
    shared/             # Reusable UI components, directives, pipes
    features/           # Business features (e.g., landing)
      landing/
        components/     # Landing-specific sections (hero, features, etc.)
    app.routes.ts       # Main routing
    app.config.ts       # Providers configuration
```

## 🎨 Reusable Design System

Maintain consistency with the ONAS Portal (`front-onas-site`):

- **Visual Identity:**
  - **Colors:** ONAS Blue (#004a99), Green (#00a651), Neutral Grays.
  - **Typography:** Lato (Primary), fallback to Sans-serif.
  - **Effects:** Subtle glassmorphism on header/cards, professional shadows.
- **Components:**
  - **Cards:** PrimeNG `p-card` with customized padding and borders.
  - **Buttons:** PrimeNG `p-button` with ONAS theme colors.
  - **Tables:** PrimeNG `p-table` for data-heavy sections (Tarification).
  - **Accordion:** PrimeNG `p-accordion` for FAQs.
- **Responsive Strategy:**
  - Mobile-first approach using Tailwind utility classes (`md:`, `lg:`).
  - Fluid typography and spacing.

## 🛠️ Dependency Management

### ❌ To be Removed (Legacy)
- `@ng-bootstrap/ng-bootstrap`
- `bootstrap` (CSS & JS)
- `jquery`, `popper.js`
- `@ngu/carousel`
- `eva-icons`
- `tslint`, `codelyzer`
- `hammerjs`

### ✅ To be Used (Modern)
- `@angular/*` (v21.0.0+)
- `primeng` (v21.0.0+)
- `primeicons` (v7.0.0+)
- `tailwindcss` (v4.0.0+)
- `@ngx-translate/core` (v17.0.0+)
- `lucide-angular` (Optional for modern icons)

## 🚀 Workflows

1. **Surgical Migration:** Migrate one section at a time.
2. **Standalone Components:** Every new component MUST be `standalone: true`.
3. **Tailwind First:** Use Tailwind for layouts and spacing; avoid custom CSS unless necessary.
4. **Validation:** Check responsiveness and translations after each component migration.

## 🤖 AI Chatbot Integration

The ONAS Public Website includes a premium AI-powered virtual assistant to help citizens with common inquiries.

### Architecture Decisions
- **Standalone First:** The chatbot is implemented as a set of standalone components and services in `src/app/shared/ai/`.
- **Signals-based State:** Uses Angular Signals (`AiChatStore`) for high-performance, reactive state management.
- **Persistence:** Chat history is automatically preserved in `sessionStorage` to maintain context during the session.
- **Enterprise UI:** Styled with Tailwind CSS 4 and PrimeNG, supporting ONAS brand colors, dark mode, and native RTL (Arabic) layouts.
- **Internationalization:** Fully integrated with `ngx-translate` for seamless FR/AR switching.
- **Implementation Strategy:** **Angular-only FAQ chatbot**. Logic is implemented deterministically within the frontend to ensure 100% availability without external backend/API dependencies.

### Components Structure
- `AiChatbotComponent`: Main floating interface (FAB + Chat Window).
- `AiChatStore`: Centralized state management for messages, loading status, and visibility.
- `AiChatService`: Deterministic FAQ logic and knowledge base (No external API).

### UX/UI Premium Refactoring (June 2026)
- **Design Philosophy:** Modern, premium virtual assistant style (Intercom/Crisp/Copilot inspired).
- **Positioning:** **Locked Bottom-Left** corner across all languages. This architectural decision prevents UX collision with the primary ONAS support actions (Numéro Vert, Phone, ScrollTop) which occupy the bottom-right.
- **Glassmorphism:** Extensive use of `backdrop-filter: blur(20px)` and semi-transparent backgrounds.
- **Header:** Compact 72px design with localized element ordering (LTR: Avatar-Title-Spacer-Actions / RTL: Actions-Spacer-Title-Avatar).
- **Composer:** Professional chat input (48px) with rounded-full wrapper and circular send button (ONAS gradient).
- **Onboarding:** Quick actions (chips) are embedded in the first message, wrapping correctly within the bubble and hiding after the first user interaction.

### Current Status (June 2026)
- **Integration Level:** Scoped to `LandingPageComponent`. The chatbot is not yet global to ensure minimal impact during initial rollout.
- **Verification:** Successfully verified for all breakpoints (1920 to mobile), RTL (Arabic), and Dark Mode.
