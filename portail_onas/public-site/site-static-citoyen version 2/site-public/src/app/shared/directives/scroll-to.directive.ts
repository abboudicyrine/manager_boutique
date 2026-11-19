import { Directive, ElementRef, Input, OnInit, HostListener, Inject, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

@Directive({
    selector: '[scrollTo]',
    standalone: true
})
export class ScrollToDirective implements OnInit {
    @Input('scrollTo') public elmID: string = '';

    constructor(
        private el: ElementRef,
        @Inject(PLATFORM_ID) private platformId: Object
    ) {}

    ngOnInit() {}

    private isBrowser(): boolean {
        return isPlatformBrowser(this.platformId);
    }

    currentYPosition(): number {
        if (!this.isBrowser()) return 0;
        // Firefox, Chrome, Opera, Safari
        if (window.pageYOffset) return window.pageYOffset;
        // Internet Explorer 6 - standards mode
        if (document.documentElement && document.documentElement.scrollTop) return document.documentElement.scrollTop;
        // Internet Explorer 6, 7 and 8
        if (document.body.scrollTop) return document.body.scrollTop;
        return 0;
    }

    elmYPosition(eID: string): number {
        if (!this.isBrowser()) return 0;
        const elm = document.getElementById(eID);
        if (!elm) return 0;

        let y = elm.offsetTop;
        let node: HTMLElement | null = elm;
        while (node && node.offsetParent && node.offsetParent !== document.body) {
            node = node.offsetParent as HTMLElement;
            y += node.offsetTop;
        }
        return y;
    }

    @HostListener('click', ['$event'])
    smoothScroll(event: Event) {
        if (!this.isBrowser() || !this.elmID) return;

        event.preventDefault();

        const stopY = this.elmYPosition(this.elmID);
        const headerOffset = 100;

        window.scrollTo({
            top: stopY - headerOffset,
            behavior: 'smooth'
        });
    }
}
