import { Component, ElementRef, inject, OnDestroy, OnInit, computed, signal, DestroyRef } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { RouterModule, Router, NavigationEnd } from '@angular/router';
import { CommonModule } from '@angular/common';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { StyleClassModule } from 'primeng/styleclass';
import { AppConfigurator } from './app.configurator';
import { LayoutService } from '@/app/core/layout/service/layout.service';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { MenuModule } from 'primeng/menu';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { BadgeModule } from 'primeng/badge';
import { DashboardStore } from '../../store/dashboard.store';
import { AuthStore } from '../../auth/auth.store';
import { LanguageService } from '../../services/language.service';
import { STORAGE_KEYS } from '../../constants/storage.constants';
import { UnifiedNotificationStore } from '../../../features/notifications/store/unified-notification.store';
import { UnifiedNotification } from '../../../features/notifications/models/unified-notification.model';
import { getNotificationCategory, getNotificationAction } from '../../../features/notifications/models/branchement-notification.model';


@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, CommonModule, StyleClassModule, AppConfigurator, TranslateModule, ButtonModule, MenuModule, TooltipModule, DividerModule, BadgeModule],
    template: ` <div class="layout-topbar">
        <div class="layout-topbar-logo-container">
         
            <a class="layout-topbar-logo gap-2 md:gap-3" routerLink="/dashboard">
  <img
    src="/assets/images/onas-logo.png"
    alt="ONAS Logo"
    class="h-8 md:h-10 w-auto shrink-0"
  />

  <div class="flex flex-col justify-center leading-tight min-w-0">
    <span class="text-sm md:text-base font-extrabold tracking-tight text-onas-ui-text-accent " [ngStyle]='{ color: "#1E3A8A" }'>
      {{ 'common.brand_name' | translate }} 
    </span>

    <span class="text-[10px] md:text-xs font-medium text-onas-text-muted truncate max-w-[180px] md:max-w-[280px]">
      {{ 'common.brand_office' | translate }}
    </span>
  </div>
</a>

            <button class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()">
                <i class="pi pi-bars"></i>
            </button>
        </div>

        <div class="layout-topbar-actions">
            <!-- Desktop Action Group -->
            <div class="desktop-action-group hidden lg:flex">
                <div class="action-pill">
                    <!-- Language Switcher -->
                    <div class="lang-switcher">
                        <button pButton label="FR" (click)="changeLang('fr')" [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('fr')" size="small" class="lang-btn"></button>
                        <button pButton label="AR" (click)="changeLang('ar')" [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('ar')" size="small" class="lang-btn font-arabic"></button>
                    </div>

                    <p-divider layout="vertical" styleClass="mx-1 !h-4 border-onas-border-card"></p-divider>

                    <button type="button" class="action-btn" (click)="toggleDarkMode()" [pTooltip]="'Mode Dark/Light'" tooltipPosition="bottom">
                        <i [ngClass]="{ 'pi ': true, 'pi-moon': layoutService.isDarkTheme(), 'pi-sun': !layoutService.isDarkTheme() }"></i>
                    </button>
                    
                 <!--    <div class="relative">
                        <button class="action-btn" pStyleClass="@next" enterFromClass="hidden" enterActiveClass="animate-scalein" leaveToClass="hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true" [pTooltip]="'Paramètres'" tooltipPosition="bottom">
                            <i class="pi pi-palette"></i>
                        </button>
                        <app-configurator />
                    </div> -->
                    <!-- Messages Dropdown -->
                    <div class="relative messages-wrapper">
                        <button type="button" class="action-btn relative" (click)="toggleMessagesDropdown($event)" [pTooltip]="'messages.title' | translate" tooltipPosition="bottom">
                            <i class="pi pi-comment"></i>
                            @if (unifiedStore.unreadMessagesCount() > 0) {
                                <span class="notification-badge">{{ unifiedStore.unreadMessagesCount() > 9 ? '9+' : unifiedStore.unreadMessagesCount() }}</span>
                            }
                        </button>
                        
                        <!-- Messages Dropdown Menu -->
                        <div class="desktop-bell-menu desktop-messages-menu" [ngClass]="{'active': messagesDropdownActive()}" (click)="$event.stopPropagation()">
                            <div class="dropdown-header flex justify-between align-items-center p-3 border-bottom border-onas-border-card">
                                <div class="flex align-items-center gap-2">
                                    <span class="font-bold text-base text-onas-ui-text-accent">{{ 'messages.title' | translate }}</span>
                                    @if (unifiedStore.unreadMessagesCount() > 0) {
                                        <span class="text-xs text-onas-text-muted font-semibold">
                                            ({{ 'messages.unread_count' | translate: { count: unifiedStore.unreadMessagesCount() } }})
                                        </span>
                                    }
                                </div>
                            </div>
                            
                            <div class="dropdown-body overflow-y-auto" style="max-height: 380px;">
                                @if (unifiedStore.loading()) {
                                    <div class="flex justify-center align-items-center p-5">
                                        <i class="pi pi-spin pi-spinner text-onas-ui-text-accent" style="font-size: 2rem"></i>
                                    </div>
                                } @else if (unifiedStore.recentMessages().length === 0) {
                                    <div class="text-center p-5 text-onas-text-muted">
                                        <i class="pi pi-envelope-open text-3xl mb-2 block"></i>
                                        <span>{{ 'messages.no_messages' | translate }}</span>
                                    </div>
                                } @else {
                                    @for (msg of unifiedStore.recentMessages().slice(0, 3); track msg.threadId) {
                                        <div class="notification-item dropdown-item flex align-items-start gap-3 p-3 border-bottom cursor-pointer hover:bg-onas-bg-soft"
                                             [ngClass]="{'unread': isMessageUnread(msg)}"
                                             (click)="onMessageClick(msg)">
                                             
                                             <div class="flex flex-column align-items-center gap-1.5 flex-shrink-0">
                                                 <div class="notification-icon"
                                                      [ngClass]="isMessageUnread(msg) ? 'bg-blue-50 text-blue-500 dark:bg-blue-950/10 dark:text-blue-400' : 'bg-gray-50 text-gray-400 dark:bg-gray-900/10 dark:text-gray-500'">
                                                      <i class="pi pi-envelope"></i>
                                                 </div>
                                                 @if (isMessageUnread(msg)) {
                                                     <span class="unread-dot"></span>
                                                 }
                                             </div>
                                             
                                             <div class="notification-content flex-grow min-w-0 text-start">
                                                 <div class="flex justify-between align-items-start mb-1 gap-2">
                                                     <div class="flex align-items-center flex-wrap gap-1">
                                                         <span class="font-bold text-sm leading-tight" [ngClass]="{'text-onas-ui-text-accent font-extrabold': isMessageUnread(msg)}">
                                                             {{ 'messages.onas_sender' | translate }}
                                                         </span>
                                                         @if (isMessageUnread(msg)) {
                                                             <span class="unread-dot inline-block align-middle" style="margin-inline-start: 0.35rem; width: 6px; height: 6px; background-color: #3B82F6; border-radius: 50%;"></span>
                                                             <span class="bg-blue-100 text-blue-800 text-[9px] font-semibold px-1.5 py-0.5 rounded-full dark:bg-blue-900/30 dark:text-blue-300" style="margin-inline-start: 0.5rem;">
                                                                 {{ msg.unreadCount }} {{ languageService.isCurrent('ar') ? 'جديد' : (msg.unreadCount === 1 ? 'nouveau' : 'nouveaux') }}
                                                             </span>
                                                         }
                                                     </div>
                                                     <span class="text-[10px] text-onas-text-muted font-medium whitespace-nowrap">
                                                         {{ getRelativeDate(msg, translate.currentLang) }}
                                                     </span>
                                                 </div>

                                                 @if (msg.unreadCount && msg.unreadCount > 0) {
                                                     <span class="text-[10px] text-onas-ui-text-accent font-bold block mb-1">
                                                         {{ msg.unreadCount }} {{ languageService.isCurrent('ar') ? 'رسائل جديدة' : (msg.unreadCount === 1 ? 'nouveau message' : 'nouveaux messages') }}
                                                     </span>
                                                 }
                                                 
                                                 <p class="text-xs text-onas-text-muted m-0 text-truncate-2 mb-2 font-medium" style="display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; line-height: 1.4;">
                                                     {{ msg.latestMessagePreview }}
                                                 </p>
  
                                                 @if (msg.targetReference) {
                                                     <span class="text-[10px] text-onas-text-muted block mb-1" [ngClass]="{'text-onas-ui-text-accent font-extrabold': isMessageUnread(msg), 'font-bold': !isMessageUnread(msg)}">
                                                         {{ 'messages.reference' | translate }}: {{ msg.targetReference }}
                                                     </span>
                                                 }
                                                 
                                                 <span class="text-[10px] font-bold text-onas-ui-text-accent hover:underline flex align-items-center gap-1">
                                                     <i class="pi pi-angle-double-right text-[10px]"></i>
                                                     {{ 'messages.consult_message' | translate }}
                                                 </span>
                                             </div>
                                        </div>
                                    }
                                }
                            </div>
                            
                            <div class="dropdown-footer p-2 text-center border-top border-onas-border-card">
                                <a class="view-all-link font-semibold text-xs py-2 block text-onas-ui-text-accent cursor-pointer" (click)="viewAllMessages()">
                                    {{ 'messages.view_all' | translate }} <i class="pi pi-chevron-right ml-1"></i>
                                </a>
                            </div>
                        </div>
                    </div>

                    <div class="relative bell-wrapper">
                        <button type="button" class="action-btn relative" (click)="toggleBellDropdown($event)" [pTooltip]="'Notifications'" tooltipPosition="bottom">
                            <i class="pi pi-bell"></i>                            @if (unifiedStore.unreadCount() > 0) {
                                <span class="notification-badge">{{ unifiedStore.unreadCount() }}</span>
                            }
                        </button>
                                                <!-- Bell Dropdown Menu -->
                        <div class="desktop-bell-menu" [ngClass]="{'active': bellDropdownActive()}" (click)="$event.stopPropagation()">
                            <div class="dropdown-header flex justify-between align-items-center p-3 border-bottom border-onas-border-card">
                                <div class="flex align-items-center gap-2">
                                    <span class="font-bold text-base text-onas-ui-text-accent">{{ 'notifications.title' | translate }}</span>
                                    @if (unifiedStore.unreadCount() > 0) {
                                        <span class="text-xs text-onas-text-muted font-semibold">
                                            ({{ 'notifications.unread_count' | translate: { count: unifiedStore.unreadCount() } }})
                                        </span>
                                    }
                                </div>
                                @if (unifiedStore.unreadCount() > 0) {
                                    <button pButton [label]="'notifications.mark_all_read' | translate" 
                                            class="p-button-text p-button-sm p-0 font-bold hover:underline text-xs" 
                                            (click)="markAllAsRead()"></button>
                                }
                            </div>
                            
                            <div class="dropdown-body overflow-y-auto" style="max-height: 380px;">
                                @if (unifiedStore.loading()) {
                                    <div class="flex justify-center align-items-center p-5">
                                        <i class="pi pi-spin pi-spinner text-onas-ui-text-accent" style="font-size: 2rem"></i>
                                    </div>
                                } @else if (unifiedStore.recentNotifications().length === 0) {
                                    <div class="text-center p-5 text-onas-text-muted">
                                        <i class="pi pi-bell-slash text-3xl mb-2 block"></i>
                                        <span>{{ 'notifications.no_notifications' | translate }}</span>
                                    </div>
                                } @else {
                                    @for (notif of unifiedStore.recentNotifications().slice(0, 3); track notif.id) {
                                        <div class="notification-item dropdown-item flex align-items-start gap-3 p-3 border-bottom cursor-pointer hover:bg-onas-bg-soft"
                                             [ngClass]="{'unread': !notif.isRead}"
                                             (click)="onNotificationClick(notif)">
                                             
                                             <!-- Unread point & Category Icon wrapper -->
                                             <div class="flex flex-column align-items-center gap-1.5 flex-shrink-0">
                                                 <div class="notification-icon"
                                                      [ngClass]="getNotificationIconModifier(notif.eventType || '')">
                                                      <i class="pi" [ngClass]="getCategoryIcon(notif.eventType || '')"></i>
                                                 </div>
                                                 @if (!notif.isRead) {
                                                     <span class="unread-dot"></span>
                                                 }
                                             </div>
                                             
                                             <div class="notification-content flex-grow min-w-0">
                                                 <div class="flex justify-between align-items-start mb-1 gap-2">
                                                     <span class="font-bold text-sm leading-tight" [ngClass]="{'text-onas-ui-text-accent font-extrabold': !notif.isRead}">
                                                         {{ languageService.isCurrent('ar') ? notif.titleAr : notif.titleFr }}
                                                     </span>
                                                     <span class="text-[10px] text-onas-text-muted font-medium whitespace-nowrap">
                                                         {{ getRelativeDate(notif, translate.currentLang) }}
                                                     </span>
                                                 </div>
                                                  
                                                  <p class="text-xs text-onas-text-muted m-0 text-truncate-2 mb-2" style="display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; line-height: 1.4;">
                                                      {{ languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr }}
                                                  </p>
 
                                                  <div class="flex justify-between align-items-center">
                                                      <!-- Action Button -->
                                                      @if (hasNotificationAction(notif)) {
                                                          <span class="text-[10px] font-bold text-onas-ui-text-accent hover:underline flex align-items-center gap-1">
                                                              <i class="pi pi-angle-double-right text-[10px]"></i>
                                                              {{ getActionButtonLabel(notif) }}
                                                          </span>
                                                      } @else {
                                                          <span></span>
                                                      }
 
                                                      @if (!notif.isRead) {
                                                          <button pButton icon="pi pi-check" 
                                                                  class="p-button-rounded p-button-text p-button-sm p-0 h-6 w-6 text-onas-text-muted hover:text-onas-ui-text-accent" 
                                                                  (click)="markAsRead(notif.id, $event)" 
                                                                  [pTooltip]="'notifications.mark_as_read' | translate" 
                                                                  tooltipPosition="left"></button>
                                                      }
                                                  </div>
                                              </div>
                                         </div>
                                    }
                                }
                            </div>
                            
                            <div class="dropdown-footer p-2 text-center border-top border-onas-border-card">
                                <a [routerLink]="['/notifications']" class="view-all-link font-semibold text-xs py-2 block text-onas-ui-text-accent" (click)="closeBellDropdown()">
                                    {{ 'notifications.view_all' | translate }} <i class="pi pi-chevron-right ml-1"></i>
                                </a>
                            </div>
                        </div>
                    </div>
                </div>
 
                <div class="relative profile-wrapper">
                    <button type="button" class="desktop-profile-btn" (click)="layoutService.onTopbarMenuToggle()">
                        <div class="profile-info mr-3 text-end">
                            <span class="name">{{ connectedUserName() | translate }}</span>
                            <span class="role">{{ connectedUserSubtitle() | translate }}</span>
                        </div>
                        <div class="avatar-circle">
                            <i class="pi pi-user"></i>
                        </div>
                    </button>
 
                    <!-- Desktop Profile Dropdown -->
                    <div class="desktop-profile-menu" [ngClass]="{'active': layoutService.layoutState().topbarMenuActive}">
                        <div class="flex flex-col p-2">
                            <button type="button" class="dropdown-item" [routerLink]="['/profil']" (click)="closeTopbarMenu()">
                                <i class="pi pi-user-edit"></i>
                                <span>{{ 'menu.profil' | translate }}</span>
                            </button>
                            <button type="button" class="dropdown-item" [routerLink]="['/parametres']" (click)="closeTopbarMenu()">
                                <i class="pi pi-cog"></i>
                                <span>{{ 'menu.parametres' | translate }}</span>
                            </button>
                            <p-divider styleClass="my-1 !opacity-50" />
                            <button type="button" class="dropdown-item logout-item" (click)="authStore.logout(); closeTopbarMenu()">
                                <i class="pi pi-sign-out"></i>
                                <span>{{ 'btn_deconecter' | translate }}</span>
                            </button>
                        </div>
                    </div>
                </div>
            </div>
 
            <!-- Mobile Action Items -->
            <button class="layout-topbar-menu-button layout-topbar-action lg:hidden" (click)="layoutService.onTopbarMenuToggle()">
                <i class="pi pi-ellipsis-v"></i>
            </button>
 
            <!-- Mobile Overlay Menu -->
            <div class="layout-topbar-menu" [ngClass]="{'layout-topbar-menu-active': layoutService.layoutState().topbarMenuActive}">
                <div class="layout-topbar-menu-content">
                    <div class="profile-header-item mb-4">
                        <div class="avatar-container">
                            <i class="pi pi-user"></i>
                        </div>
                        <div class="user-details">
                            <span class="name">{{ connectedUserName() | translate }}</span>
                            <span class="role">{{ connectedUserSubtitle() | translate }}</span>
                        </div>
                    </div>
 
                    <div class="flex flex-col gap-1">
                        <div class="mobile-lang-group mb-2">
                            <button pButton label="FR" (click)="changeLang('fr')" [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('fr')" size="small" class="flex-1"></button>
                            <button pButton label="AR" (click)="changeLang('ar')" [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('ar')" size="small" class="flex-1 font-arabic"></button>
                        </div>
 
                        <button type="button" class="dropdown-item" (click)="toggleDarkMode()">
                            <i [ngClass]="{ 'pi ': true, 'pi-moon': layoutService.isDarkTheme(), 'pi-sun': !layoutService.isDarkTheme() }"></i>
                            <span>{{ layoutService.isDarkTheme() ? 'Mode Clair' : 'Mode Sombre' }}</span>
                        </button>
                        
                        <div class="relative">
                            <button type="button" class="dropdown-item" pStyleClass="@next" enterFromClass="hidden" enterActiveClass="animate-scalein" leaveToClass="hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true">
                                <i class="pi pi-palette"></i>
                                <span>Thème & Couleurs</span>
                            </button>
                            <app-configurator class="!static !w-full !p-3 !bg-onas-bg-soft !mt-2 !shadow-none !border-none !rounded-xl" />
                        </div>
 
                        <button type="button" class="dropdown-item flex justify-content-between align-items-center w-full" [routerLink]="['/notifications']" (click)="closeTopbarMenu()">
                            <span class="flex align-items-center">
                                <i class="pi pi-comment"></i>
                                <span>{{ 'menu.messages' | translate }}</span>
                            </span>
                            @if (unifiedStore.unreadMessagesCount() > 0) {
                                <span style="background: var(--p-red-500); color: #fff; font-size: 8px; font-weight: 900; height: 14px; min-width: 14px; display: inline-flex; align-items: center; justify-content: center; border-radius: 10px; padding: 0 4px; margin-inline-start: auto;">
                                    {{ unifiedStore.unreadMessagesCount() > 9 ? '9+' : unifiedStore.unreadMessagesCount() }}
                                </span>
                            }
                        </button>
 
                        <button type="button" class="dropdown-item flex justify-content-between align-items-center w-full" [routerLink]="['/notifications']" (click)="closeTopbarMenu()">
                            <span class="flex align-items-center">
                                <i class="pi pi-bell"></i>
                                <span>{{ 'menu.notifications' | translate }}</span>
                            </span>
                            @if (unifiedStore.unreadCount() > 0) {
                                <span style="background: var(--p-red-500); color: #fff; font-size: 8px; font-weight: 900; height: 14px; min-width: 14px; display: inline-flex; align-items: center; justify-content: center; border-radius: 10px; padding: 0 4px; margin-inline-start: auto;">
                                    {{ unifiedStore.unreadCount() > 9 ? '9+' : unifiedStore.unreadCount() }}
                                </span>
                            }
                        </button>
                        <button type="button" class="dropdown-item" [routerLink]="['/profil']" (click)="closeTopbarMenu()">
                            <i class="pi pi-user-edit"></i>
                            <span>{{ 'menu.profil' | translate }}</span>
                        </button>
                        
                        <p-divider styleClass="my-2" />
                        
                        <button type="button" class="dropdown-item logout-item" (click)="authStore.logout(); closeTopbarMenu()">
                            <i class="pi pi-sign-out"></i>
                            <span>{{ 'btn_deconecter' | translate }}</span>
                        </button>
                    </div>
                </div>
            </div>
        </div>
    </div>`
})
export class AppTopbar implements OnInit, OnDestroy {
    layoutService = inject(LayoutService);
    languageService = inject(LanguageService);
    store = inject(DashboardStore);
    protected authStore = inject(AuthStore);
    unifiedStore = inject(UnifiedNotificationStore);
    router = inject(Router);
    el = inject(ElementRef);
    protected translate = inject(TranslateService);
    private destroyRef = inject(DestroyRef);

    bellDropdownActive = signal<boolean>(false);
    messagesDropdownActive = signal<boolean>(false);
    currentTime = signal<number>(Date.now());
    private _cleanup: (() => void) | null = null;
    private bellOutsideClickListener: ((event: MouseEvent) => void) | null = null;
    private messagesOutsideClickListener: ((event: MouseEvent) => void) | null = null;

    protected readonly connectedUserName = computed(() => {
        const user = this.authStore.user();
        if (user) {
            const userObj = user as any;
            const prenom = userObj.firstName || userObj.prenom || '';
            const nom = userObj.lastName || userObj.nom || '';
            if (prenom || nom) {
                return `${prenom} ${nom}`.trim();
            }
            if (user.name && user.name.trim() !== '') {
                return user.name.trim();
            }
            if (user.login) {
                return user.login;
            }
        }
        const loginHeader = localStorage.getItem(STORAGE_KEYS.LOGIN_HEADER) || sessionStorage.getItem(STORAGE_KEYS.LOGIN_HEADER);
        if (loginHeader) {
            return loginHeader;
        }
        return 'topbar.connected_user';
    });

    protected readonly connectedUserSubtitle = computed(() => {
        const user = this.authStore.user();
        if (user) {
            const userObj = user as any;
            const profile = userObj.profileLabel || userObj.roleLabel || userObj.role || userObj.status || userObj.profile;
            if (profile && typeof profile === 'string' && profile.trim() !== '') {
                return profile.trim();
            }
        }
        return 'topbar.connected_user';
    });

    private outsideClickListener: ((event: MouseEvent) => void) | null = null;

    constructor() {
        this.bindOutsideClickListener();
    }

    ngOnInit() {
        this.unifiedStore.loadUnreadCount();

        // Refresh when navigating (e.g. returning from communication thread)
        this.router.events
            .pipe(
                filter(event => event instanceof NavigationEnd),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe(() => {
                this.unifiedStore.loadNotifications();
            });

        // Refresh count/lists on a 60s interval
        const intervalId = setInterval(() => {
            this.currentTime.set(Date.now());
            this.unifiedStore.loadUnreadCount();
            if (this.bellDropdownActive() || this.messagesDropdownActive()) {
                this.unifiedStore.loadNotifications();
            }
        }, 60000);

        // Refresh when returning focus to the page
        const focusListener = () => {
            this.currentTime.set(Date.now());
            this.unifiedStore.loadUnreadCount();
            if (this.bellDropdownActive() || this.messagesDropdownActive()) {
                this.unifiedStore.loadNotifications();
            }
        };
        window.addEventListener('focus', focusListener);

        // Close on Escape key
        const escapeListener = (e: KeyboardEvent) => {
            if (e.key === 'Escape') {
                this.bellDropdownActive.set(false);
                this.messagesDropdownActive.set(false);
                this.layoutService.layoutState.update((state) => ({ ...state, topbarMenuActive: false }));
            }
        };
        document.addEventListener('keydown', escapeListener);

        this._cleanup = () => {
            clearInterval(intervalId);
            window.removeEventListener('focus', focusListener);
            document.removeEventListener('keydown', escapeListener);
        };

        this.bindBellOutsideClickListener();
    }

    toggleBellDropdown(event: MouseEvent) {
        event.stopPropagation();
        const nextState = !this.bellDropdownActive();
        this.bellDropdownActive.set(nextState);
        if (nextState) {
            this.currentTime.set(Date.now());
            this.unifiedStore.loadNotifications();
            // Close other topbar menus
            this.messagesDropdownActive.set(false);
            this.layoutService.layoutState.update((state) => ({ ...state, topbarMenuActive: false }));
        }
    }

    toggleMessagesDropdown(event: MouseEvent) {
        event.stopPropagation();
        const nextState = !this.messagesDropdownActive();
        this.messagesDropdownActive.set(nextState);
        if (nextState) {
            this.currentTime.set(Date.now());
            this.unifiedStore.loadNotifications();
            // Close other topbar menus
            this.bellDropdownActive.set(false);
            this.layoutService.layoutState.update((state) => ({ ...state, topbarMenuActive: false }));
        }
    }

    closeBellDropdown() {
        this.bellDropdownActive.set(false);
    }

    closeMessagesDropdown() {
        this.messagesDropdownActive.set(false);
    }

    onMessageClick(msg: any) {
        this.closeMessagesDropdown();
        const threadId = msg?.threadId || msg?.actionTargetId;
        if (threadId) {
            this.router.navigate(['/communications', threadId]);
        }
    }

    viewAllMessages() {
        this.closeMessagesDropdown();
        this.router.navigate(['/notifications']);
    }

    markAsRead(id: string, event: MouseEvent) {
        event.stopPropagation();
        this.unifiedStore.markAsRead(id);
    }

    markAllAsRead() {
        this.unifiedStore.markAllAsRead();
    }

    onNotificationClick(notif: UnifiedNotification) {
        this.markAsRead(notif.id, { stopPropagation: () => {} } as MouseEvent);
        this.closeBellDropdown();

        const action = getNotificationAction(notif);
        if (action.hasAction && action.route.length > 0) {
            this.router.navigate(action.route, { queryParams: action.queryParams });
        }
    }

    hasNotificationAction(notif: UnifiedNotification): boolean {
        return getNotificationAction(notif).hasAction;
    }

    isMessageUnread(msg: any): boolean {
        return (msg?.unreadCount ?? 0) > 0;
    }

    getRelativeDate(notif: any, currentLang: string): string {
        const dateString = notif.createdAt;
        const legacyDate = notif.legacyDate;
        
        let date: Date;
        if (dateString) {
            let formatStr = dateString;
            if (!formatStr.includes('Z') && !formatStr.includes('+') && !/[-+]\d{2}:\d{2}$/.test(formatStr)) {
                formatStr = formatStr + 'Z';
            }
            date = new Date(formatStr);
        } else if (legacyDate) {
            const parts = legacyDate.split(' ');
            if (parts.length >= 1) {
                const dateParts = parts[0].split('/');
                if (dateParts.length === 3) {
                    const day = parseInt(dateParts[0], 10);
                    const month = parseInt(dateParts[1], 10) - 1;
                    const year = parseInt(dateParts[2], 10);
                    let hours = 0;
                    let mins = 0;
                    if (parts.length >= 2) {
                        const timeParts = parts[1].split(':');
                        if (timeParts.length >= 2) {
                            hours = parseInt(timeParts[0], 10);
                            mins = parseInt(timeParts[1], 10);
                        }
                    }
                    date = new Date(year, month, day, hours, mins);
                } else {
                    date = new Date(legacyDate);
                }
            } else {
                date = new Date(legacyDate);
            }
        } else {
            return '';
        }

        if (isNaN(date.getTime())) {
            return legacyDate || '';
        }
        
        const now = new Date(this.currentTime());
        const diffMs = now.getTime() - date.getTime();
        const diffMins = Math.floor(diffMs / 60000);
        const diffHours = Math.floor(diffMs / 3600000);
        
        const isAr = currentLang === 'ar';
        
        if (diffMins < 1) {
            return isAr ? 'الآن' : "À l'instant";
        }
        if (diffMins < 60) {
            if (isAr) {
                if (diffMins === 1) return 'منذ دقيقة';
                if (diffMins === 2) return 'منذ دقيقتين';
                return `منذ ${diffMins} دقيقة`;
            }
            return `Il y a ${diffMins} min`;
        }
        if (diffHours < 24) {
            if (isAr) {
                if (diffHours === 1) return 'منذ ساعة';
                if (diffHours === 2) return 'منذ ساعتين';
                return `منذ ${diffHours} ساعات`;
            }
            return `Il y a ${diffHours} h`;
        }
        
        const yesterday = new Date(now);
        yesterday.setDate(now.getDate() - 1);
        if (date.toDateString() === yesterday.toDateString()) {
            return isAr ? 'أمس' : 'Hier';
        }
        
        const day = date.getDate();
        const monthsFr = ['janv.', 'févr.', 'mars', 'avr.', 'mai', 'juin', 'juil.', 'août', 'sept.', 'oct.', 'nov.', 'déc.'];
        const monthsAr = ['جانفي', 'فيفري', 'مارس', 'أفريل', 'ماي', 'جوان', 'جويلية', 'أوت', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'];
        const month = date.getMonth();
        
        return isAr ? `${day} ${monthsAr[month]}` : `${day} ${monthsFr[month]}`;
    }

    getCategoryBgClass(eventType: string): string {
        const category = getNotificationCategory(eventType);
        switch (category) {
            case 'SUCCESS':
                return 'bg-green-50 text-green-600 dark:bg-green-950/20 dark:text-green-400';
            case 'ACTION_REQUIRED':
                return 'bg-red-50 text-red-600 dark:bg-red-950/20 dark:text-red-400';
            case 'WARNING':
                return 'bg-orange-50 text-orange-600 dark:bg-orange-950/20 dark:text-orange-400';
            case 'ERROR':
                return 'bg-red-100 text-red-700 dark:bg-red-950/30 dark:text-red-400';
            case 'PAYMENT':
                return 'bg-blue-50 text-blue-600 dark:bg-blue-950/20 dark:text-blue-400';
            case 'INFORMATION':
            default:
                return 'bg-blue-50 text-blue-500 dark:bg-blue-950/10 dark:text-blue-400';
        }
    }

    getNotificationIconModifier(eventType: string): string {
        const category = getNotificationCategory(eventType);
        switch (category) {
            case 'SUCCESS':
                return 'notification-icon--success';
            case 'ACTION_REQUIRED':
            case 'WARNING':
                return 'notification-icon--warning';
            case 'ERROR':
                return 'notification-icon--error';
            case 'PAYMENT':
            case 'INFORMATION':
            default:
                return 'notification-icon--info';
        }
    }

    getCategoryIcon(eventType: string): string {
        const category = getNotificationCategory(eventType);
        switch (category) {
            case 'SUCCESS':
                return 'pi-check-circle';
            case 'ACTION_REQUIRED':
                return 'pi-exclamation-circle';
            case 'WARNING':
                return 'pi-exclamation-triangle';
            case 'ERROR':
                return 'pi-times-circle';
            case 'PAYMENT':
                return 'pi-credit-card';
            case 'INFORMATION':
            default:
                return 'pi-info-circle';
        }
    }

    getActionButtonLabel(notif: UnifiedNotification): string {
        const action = getNotificationAction(notif);
        return this.translate.instant(action.labelKey);
    }

    toggleDarkMode() {
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            darkTheme: !state.darkTheme
        }));
    }

    changeLang(lang: string) {
        this.languageService.setLanguage(lang);
    }

    closeTopbarMenu() {
        this.layoutService.layoutState.update((state) => ({
            ...state,
            topbarMenuActive: false
        }));
    }

    private bindOutsideClickListener() {
        if (!this.outsideClickListener) {
            this.outsideClickListener = (event: MouseEvent) => {
                if (this.isOutsideClicked(event)) {
                    this.layoutService.layoutState.update((prev) => ({ ...prev, topbarMenuActive: false }));
                }
            };
            document.addEventListener('click', this.outsideClickListener);
        }
    }

    private unbindOutsideClickListener() {
        if (this.outsideClickListener) {
            document.removeEventListener('click', this.outsideClickListener);
            this.outsideClickListener = null;
        }
    }

    private isOutsideClicked(event: MouseEvent): boolean {
        if (!this.layoutService.layoutState().topbarMenuActive) {
            return false;
        }

        const topbarButtonEl = document.querySelector('.layout-topbar-menu-button');
        const topbarMenuEl = document.querySelector('.layout-topbar-menu');
        const desktopMenuEl = document.querySelector('.desktop-profile-menu');
        const profileBtnEl = document.querySelector('.desktop-profile-btn');

        return !(
            topbarMenuEl?.isSameNode(event.target as Node) ||
            topbarMenuEl?.contains(event.target as Node) ||
            topbarButtonEl?.isSameNode(event.target as Node) ||
            topbarButtonEl?.contains(event.target as Node) ||
            desktopMenuEl?.isSameNode(event.target as Node) ||
            desktopMenuEl?.contains(event.target as Node) ||
            profileBtnEl?.isSameNode(event.target as Node) ||
            profileBtnEl?.contains(event.target as Node)
        );
    }

    private bindBellOutsideClickListener() {
        if (!this.bellOutsideClickListener) {
            this.bellOutsideClickListener = (event: MouseEvent) => {
                if (this.isBellOutsideClicked(event)) {
                    this.bellDropdownActive.set(false);
                }
            };
            document.addEventListener('click', this.bellOutsideClickListener);
        }
        if (!this.messagesOutsideClickListener) {
            this.messagesOutsideClickListener = (event: MouseEvent) => {
                if (this.isMessagesOutsideClicked(event)) {
                    this.messagesDropdownActive.set(false);
                }
            };
            document.addEventListener('click', this.messagesOutsideClickListener);
        }
    }

    private unbindBellOutsideClickListener() {
        if (this.bellOutsideClickListener) {
            document.removeEventListener('click', this.bellOutsideClickListener);
            this.bellOutsideClickListener = null;
        }
        if (this.messagesOutsideClickListener) {
            document.removeEventListener('click', this.messagesOutsideClickListener);
            this.messagesOutsideClickListener = null;
        }
    }

    private isBellOutsideClicked(event: MouseEvent): boolean {
        if (!this.bellDropdownActive()) {
            return false;
        }
        const bellButtonEl = document.querySelector('.bell-wrapper .action-btn');
        const bellMenuEl = document.querySelector('.desktop-bell-menu:not(.desktop-messages-menu)');
        return !(
            bellMenuEl?.isSameNode(event.target as Node) ||
            bellMenuEl?.contains(event.target as Node) ||
            bellButtonEl?.isSameNode(event.target as Node) ||
            bellButtonEl?.contains(event.target as Node)
        );
    }

    private isMessagesOutsideClicked(event: MouseEvent): boolean {
        if (!this.messagesDropdownActive()) {
            return false;
        }
        const messagesButtonEl = document.querySelector('.messages-wrapper .action-btn');
        const messagesMenuEl = document.querySelector('.desktop-messages-menu');
        return !(
            messagesMenuEl?.isSameNode(event.target as Node) ||
            messagesMenuEl?.contains(event.target as Node) ||
            messagesButtonEl?.isSameNode(event.target as Node) ||
            messagesButtonEl?.contains(event.target as Node)
        );
    }

    ngOnDestroy() {
        this.unbindOutsideClickListener();
        this.unbindBellOutsideClickListener();
        if (this._cleanup) {
            this._cleanup();
        }
    }
}
