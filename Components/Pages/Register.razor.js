// Cache le bouton flottant « S'inscrire » quand le formulaire d'inscription est à l'écran.
let observateur = null;

export function observerFormulaire(idFormulaire) {
    arreterObservation();

    const formulaire = document.getElementById(idFormulaire);
    if (!formulaire) return;

    observateur = new IntersectionObserver(([entree]) => {
        // On cherche le bouton à chaque fois : Blazor peut l'avoir re-rendu
        const bouton = document.querySelector(".register-fab");
        bouton?.classList.toggle("register-fab--cache", entree.isIntersecting);
    }, { threshold: 0.1 });

    observateur.observe(formulaire);
}

export function arreterObservation() {
    observateur?.disconnect();
    observateur = null;
}
