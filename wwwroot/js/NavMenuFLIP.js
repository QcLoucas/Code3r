window.menuFlip = {
    first: null,

    capture: function (element) {
        const rect = element.getBoundingClientRect();

        this.first = {
            rect,
            opacity: getComputedStyle(element).opacity
        };
    },

    cancel: function (element) {
        element.getAnimations().forEach(animation => animation.cancel());
        this.first = null;
    },

    play: function (element, targetElement) {
        if (!this.first) {
            return;
        }

        const first = this.first;
        const last = targetElement.getBoundingClientRect();
        const deltaX = first.rect.left - last.left;
        const deltaY = first.rect.top - last.top;
        const scaleX = first.rect.width / last.width;
        const scaleY = first.rect.height / last.height;
        const opacity = getComputedStyle(element).opacity;

        this.cancel(element);

        element.animate(
            [
                {
                    opacity: first.opacity,
                    transform: `translate(${deltaX}px, ${deltaY}px) scale(${scaleX}, ${scaleY})`,
                    offset: 0
                },
                {
                    opacity,
                    transform: `translate(${deltaX}px, ${deltaY}px) scale(${scaleX}, ${scaleY})`,
                    offset: 0.56
                },
                {
                    opacity,
                    transform: "none",
                    offset: 1
                }
            ],
            {
                duration: 500,
                easing: "cubic-bezier(0.2, 0.8, 0.2, 1)",
                fill: "forwards"
            }
        );
    }
};