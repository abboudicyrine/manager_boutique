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
        label: 'GESTION_CLIENTELE',
        items: [
            {
                label: 'menu.citoyens',
                icon: 'pi pi-users',
                routerLink: ['/citoyens']
            },
            {
                label: 'menu.demandesBranchement',
                icon: 'pi pi-file',
                routerLink: ['/gestion-branchements']
            },
            {
                label: 'menu.piecesJointes',
                icon: 'pi pi-paperclip',
                routerLink: ['/pieces-jointes']
            },
            {
                label: 'menu.paiements',
                icon: 'pi pi-credit-card',
                routerLink: ['/paiements']
            }
        ]
    },
    {
        label: 'ADMINISTRATION',
        items: [
            {
                label: 'menu.utilisateurs',
                icon: 'pi pi-user-edit',
                routerLink: ['/administrateurs']
            },
            {
                label: 'menu.notifications',
                icon: 'pi pi-bell',
                routerLink: ['/notifications']
            },
            {
                label: 'menu.parametres',
                icon: 'pi pi-cog',
                routerLink: ['/parametres']
            },
            {
                label: 'menu.supervision',
                icon: 'pi pi-shield',
                routerLink: ['/supervision']
            }
        ]
    }
];
