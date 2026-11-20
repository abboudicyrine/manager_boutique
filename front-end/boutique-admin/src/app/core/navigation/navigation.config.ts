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
        label: 'menu.suppliers',
        icon: 'pi pi-fw pi-truck',
        routerLink: ['/suppliers']
    },
    {
        label: 'menu.invoices',
        icon: 'pi pi-fw pi-file-check',
        routerLink: ['/invoices']
    },
    {
        label: 'menu.payments',
        icon: 'pi pi-fw pi-money-bill',
        routerLink: ['/payments']
    },
    {
        label: 'menu.settings',
        icon: 'pi pi-fw pi-cog',
        routerLink: ['/settings']
    }
];
