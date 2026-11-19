export interface MenuItem {
    label: string;
    icon?: string;
    routerLink?: string[];
    items?: MenuItem[];
    separator?: boolean;
    role?: string[];
}

export const NAVIGATION_CONFIG: MenuItem[] = [
    {
        label: 'MENU_PRINCIPAL',
        items: [
            {
                label: 'menu.dashboard',
                icon: 'pi pi-home',
                routerLink: ['/dashboard']
            }
        ]
    },
    {
        label: 'GESTION_SERVICES',
        items: [
            {
                label: 'menu.polices',
                icon: 'pi pi-file',
                routerLink: ['/polices']
            },
            {
                label: 'menu.reclamations',
                icon: 'pi pi-comments',
                routerLink: ['/reclamations']
            },
            {
                label: 'menu.factures',
                icon: 'pi pi-wallet',
                routerLink: ['/factures']
            },
            {
                label: 'menu.demande_branchement',
                icon: 'pi pi-map-marker',
                routerLink: ['/branchement/nouvelle-demande']
            },
            {
                label: 'menu.suivi_demandes',
                icon: 'pi pi-list',
                routerLink: ['/branchement/suivi']
            }
        ]
    },
    {
        label: 'MON_COMPTE',
        items: [
            {
                label: 'menu.notifications',
                icon: 'pi pi-bell',
                routerLink: ['/notifications']
            },
            {
                label: 'menu.profil',
                icon: 'pi pi-user',
                routerLink: ['/profil']
            },
            {
                label: 'menu.parametres',
                icon: 'pi pi-cog',
                routerLink: ['/parametres']
            }
        ]
    }
];
