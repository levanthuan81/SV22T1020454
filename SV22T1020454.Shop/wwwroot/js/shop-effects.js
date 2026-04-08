// ========================================
// SHOP HOÀNH TRÁNG - Premium Effects
// ========================================

(function () {
    'use strict';

    // Smooth page transitions
    document.addEventListener('DOMContentLoaded', function () {
        const mainContent = document.querySelector('.shop-main');
        if (mainContent) {
            mainContent.style.opacity = '0';
            setTimeout(() => {
                mainContent.style.transition = 'opacity 0.5s ease';
                mainContent.style.opacity = '1';
            }, 100);
        }

        // Animate elements on scroll
        const animateOnScroll = function () {
            const elements = document.querySelectorAll('.feature-box, .product-card, .content-box');

            elements.forEach(element => {
                const elementPosition = element.getBoundingClientRect().top;
                const screenPosition = window.innerHeight;

                if (elementPosition < screenPosition - 50) {
                    element.style.opacity = '0';
                    element.style.transform = 'translateY(30px)';

                    setTimeout(() => {
                        element.style.transition = 'all 0.6s ease';
                        element.style.opacity = '1';
                        element.style.transform = 'translateY(0)';
                    }, 100);
                }
            });
        };

        setTimeout(animateOnScroll, 200);
        window.addEventListener('scroll', animateOnScroll);
    });

    // Toast notification
    window.showToast = function (message, type = 'success') {
        const toastContainer = document.getElementById('toast-container') || createToastContainer();

        const toast = document.createElement('div');
        toast.className = `toast-premium toast show`;
        toast.style.cssText = `
            position: fixed;
            bottom: 20px;
            right: 20px;
            z-index: 9999;
            min-width: 280px;
            animation: slideIn 0.3s ease;
        `;

        const icon = type === 'success' ? 'check-circle-fill' : 'exclamation-triangle-fill';
        const bgColor = type === 'success' ? '#10b981' : '#ef4444';

        toast.innerHTML = `
            <div class="d-flex align-items-center p-3" style="background: white; border-radius: 12px; box-shadow: 0 10px 40px rgba(0,0,0,0.15); border-left: 4px solid ${bgColor};">
                <i class="bi bi-${icon}" style="color: ${bgColor}; font-size: 1.25rem; margin-right: 12px;"></i>
                <div class="flex-grow-1">
                    <strong style="color: #1e293b;">${message}</strong>
                </div>
                <button type="button" class="btn-close" onclick="this.parentElement.parentElement.remove()"></button>
            </div>
        `;

        toastContainer.appendChild(toast);

        setTimeout(() => {
            toast.style.animation = 'fadeOut 0.3s ease';
            setTimeout(() => toast.remove(), 300);
        }, 3000);
    };

    function createToastContainer() {
        const container = document.createElement('div');
        container.id = 'toast-container';
        container.style.cssText = 'position: fixed; bottom: 20px; right: 20px; z-index: 9999;';
        document.body.appendChild(container);
        return container;
    }

    // Add to cart animation
    window.animateAddToCart = function (buttonElement) {
        buttonElement.classList.add('btn-loading');
        const originalText = buttonElement.innerHTML;
        buttonElement.innerHTML = '<i class="bi bi-check-lg"></i> Đã thêm';

        setTimeout(() => {
            buttonElement.innerHTML = originalText;
            buttonElement.classList.remove('btn-loading');
            showToast('Thêm vào giỏ hàng thành công!', 'success');
        }, 800);
    };
})();

// Add animation styles
const style = document.createElement('style');
style.textContent = `
    @keyframes fadeOut {
        from { opacity: 1; transform: translateX(0); }
        to { opacity: 0; transform: translateX(100px); }
    }
    
    @keyframes slideIn {
        from { opacity: 0; transform: translateX(100px); }
        to { opacity: 1; transform: translateX(0); }
    }
    
    .btn-loading {
        opacity: 0.7;
        pointer-events: none;
    }
`;
document.head.appendChild(style);