// Script pour la page de détails de carte
document.addEventListener('DOMContentLoaded', function() {
    // Masquer le tooltip après 5 secondes
    const tooltip = document.querySelector('.tooltip-custom');
    if (tooltip) {
        setTimeout(() => {
            tooltip.style.opacity = '0';
            tooltip.style.transition = 'opacity 0.5s ease';
            setTimeout(() => {
                tooltip.remove();
            }, 500);
        }, 5000);
    }

    // Animation pour les cartes similaires
    const similarCards = document.querySelectorAll('.similar-card');
    similarCards.forEach(card => {
        card.addEventListener('mouseenter', function() {
            this.style.transform = 'translateY(-8px)';
            this.style.boxShadow = '0 8px 20px rgba(0,0,0,0.15)';
        });
        
        card.addEventListener('mouseleave', function() {
            this.style.transform = 'translateY(0)';
            this.style.boxShadow = 'none';
        });
    });

    // Gestion du bouton "Ajouter au panier"
    const addToCartBtn = document.querySelector('.btn-add-cart');
    if (addToCartBtn) {
        addToCartBtn.addEventListener('click', function() {
            // Animation de feedback
            const originalText = this.innerHTML;
            this.innerHTML = '<i class="bi bi-check-circle"></i> Ajouté !';
            this.style.backgroundColor = '#28a745';
            
            setTimeout(() => {
                this.innerHTML = originalText;
                this.style.backgroundColor = '';
            }, 2000);
        });
    }
});
