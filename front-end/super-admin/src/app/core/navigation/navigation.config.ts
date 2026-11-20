export interface NavigationItem {
    label: string;
    icon?: string;
    routerLink?: string[];
    items?: NavigationItem[];
    separator?: boolean;
}

export const NAVIGATION_CONFIG: NavigationItem[] = [
    {
        label: 'menu.dashboard',
        icon: 'pi pi-fw pi-home',
        routerLink: ['/dashboard']
    },
    {
        label: 'menu.admin_boutiques',
        icon: 'pi pi-fw pi-users',
        routerLink: ['/admin-boutiques']
    },
    {
        label: 'menu.subscriptions',
        icon: 'pi pi-fw pi-id-card',
        routerLink: ['/subscriptions']
    },
    {
        label: 'menu.settings',
        icon: 'pi pi-fw pi-cog',
        routerLink: ['/settings']
    }
];
