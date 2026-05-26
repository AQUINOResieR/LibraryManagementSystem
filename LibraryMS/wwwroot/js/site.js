(() => {
  const sidebar = document.getElementById("appSidebar");
  const openBtn = document.getElementById("sidebarOpenBtn");
  const closeBtn = document.getElementById("sidebarCloseBtn");

  if (openBtn && sidebar) {
    openBtn.addEventListener("click", () => sidebar.classList.add("is-open"));
  }

  if (closeBtn && sidebar) {
    closeBtn.addEventListener("click", () =>
      sidebar.classList.remove("is-open"),
    );
  }

  const modalEl = document.getElementById("confirmDeleteModal");
  const confirmDeleteButton = document.getElementById("confirmDeleteButton");
  const confirmDeleteMessage = document.getElementById("confirmDeleteMessage");
  let pendingDeleteForm = null;

  if (modalEl) {
    const modal = new bootstrap.Modal(modalEl);
    document.querySelectorAll(".btn-delete").forEach((btn) => {
      btn.addEventListener("click", (event) => {
        pendingDeleteForm = event.target.closest("form");
        if (confirmDeleteMessage) {
          confirmDeleteMessage.textContent =
            event.target.dataset.deleteText ||
            "Are you sure you want to delete this item?";
        }
        modal.show();
      });
    });

    if (confirmDeleteButton) {
      confirmDeleteButton.addEventListener("click", () => {
        if (pendingDeleteForm) {
          pendingDeleteForm.submit();
        }
      });
    }
  }

  document.querySelectorAll(".toast").forEach((toastEl) => {
    const toast = new bootstrap.Toast(toastEl, { delay: 3500 });
    toast.show();
  });

  // Password Strength Checker - validates password requirements
  const checkPasswordStrength = (password, email = "", username = "") => {
    const requirements = {
      hasLength: password.length >= 8,
      hasUpper: /[A-Z]/.test(password),
      hasLower: /[a-z]/.test(password),
      hasDigit: /[0-9]/.test(password),
      hasSpecial: /[!@#$%^&*\-_=+\[\]{}|;:'""<>,.?/`~\\]/.test(password),
      noConsecutive: !/(.)\1{3,}/.test(password),
      noEmailSubstring:
        !email || !password.toLowerCase().includes(email.toLowerCase()),
      noUsernameSubstring:
        !username || !password.toLowerCase().includes(username.toLowerCase()),
    };

    const score = Object.values(requirements).filter(Boolean).length;
    let level = "Weak";
    if (score >= 6) level = "Very Strong";
    else if (score >= 5) level = "Strong";
    else if (score >= 3) level = "Fair";

    return { requirements, score, level };
  };

  // Update password strength meter UI
  const updateStrengthMeter = (inputId, barId, levelId, checklistPrefix) => {
    const input = document.getElementById(inputId);
    const bar = document.getElementById(barId);
    const level = document.getElementById(levelId);

    if (!input || !bar || !level) return;

    input.addEventListener("keyup", () => {
      const email = document.querySelector('input[type="email"]')?.value || "";
      const username =
        document.querySelector('input[type="text"][name*="FirstName"]')
          ?.value || "";

      const strength = checkPasswordStrength(input.value, email, username);
      const { requirements, score, level: levelText } = strength;

      // Update progress bar width and color
      const percentage = (score / 6) * 100;
      bar.style.width = percentage + "%";
      bar.className = "strength-bar-fill";

      if (levelText === "Weak") bar.classList.add("strength-weak");
      else if (levelText === "Fair") bar.classList.add("strength-fair");
      else if (levelText === "Strong") bar.classList.add("strength-strong");
      else if (levelText === "Very Strong")
        bar.classList.add("strength-very-strong");

      // Update strength level text
      level.textContent = `Password strength: ${levelText}`;
      level.className = "strength-level";
      if (levelText === "Weak") level.classList.add("weak");
      else if (levelText === "Fair") level.classList.add("fair");
      else if (levelText === "Strong") level.classList.add("strong");
      else if (levelText === "Very Strong") level.classList.add("very-strong");

      // Update checklist items
      const updateChecklist = (reqKey, elementId) => {
        const item = document.getElementById(elementId);
        if (item) {
          item.classList.toggle("checked", requirements[reqKey]);
        }
      };

      updateChecklist("hasLength", checklistPrefix + "-length");
      updateChecklist("hasUpper", checklistPrefix + "-upper");
      updateChecklist("hasLower", checklistPrefix + "-lower");
      updateChecklist("hasDigit", checklistPrefix + "-digit");
      updateChecklist("hasSpecial", checklistPrefix + "-special");
      updateChecklist("noConsecutive", checklistPrefix + "-consecutive");
    });
  };

  // Initialize password strength meters for Register page
  updateStrengthMeter(
    "registerPassword",
    "registerStrengthBar",
    "registerStrengthLevel",
    "req",
  );

  // Initialize password strength meters for Change Password page
  updateStrengthMeter(
    "changePassword",
    "changeStrengthBar",
    "changeStrengthLevel",
    "change-req",
  );

  // Debounce function for search API calls
  const debounce = (func, wait) => {
    let timeout;
    return (...args) => {
      clearTimeout(timeout);
      timeout = setTimeout(() => func(...args), wait);
    };
  };

  // Search suggestions functionality
  const searchInput = document.getElementById("search");
  const suggestionsDropdown = document.getElementById("searchSuggestions");
  const placeholderCover = "/uploads/books/placeholder-book.svg";

  if (searchInput && suggestionsDropdown) {
    // Debounced search function
    const performSearch = debounce(async (query) => {
      if (!query || query.length < 2) {
        suggestionsDropdown.classList.remove("active");
        suggestionsDropdown.innerHTML = "";
        return;
      }

      try {
        const response = await fetch(
          `/Books/SearchSuggestions?q=${encodeURIComponent(query)}`,
          {
            method: "POST",
            headers: {
              "Content-Type": "application/json",
            },
          },
        );

        if (response.ok) {
          const results = await response.json();

          if (results && results.length > 0) {
            suggestionsDropdown.innerHTML = results
              .map(
                (book) => `
              <div class="suggestion-item" onclick="window.location.href='/Books/Details/${book.bookId}'">
                <img src="${book.coverImageUrl || placeholderCover}" alt="${book.title}" class="suggestion-thumbnail" />
                <div class="suggestion-text">
                  <div class="suggestion-title">${book.title}</div>
                  <div class="suggestion-author">${book.author}</div>
                </div>
              </div>
            `,
              )
              .join("");
            suggestionsDropdown.classList.add("active");
          } else {
            suggestionsDropdown.classList.remove("active");
            suggestionsDropdown.innerHTML = "";
          }
        }
      } catch (error) {
        console.error("Search error:", error);
        suggestionsDropdown.classList.remove("active");
      }
    }, 300); // 300ms debounce delay

    // Search on input keyup
    searchInput.addEventListener("keyup", (e) => {
      performSearch(e.target.value);
    });

    // Close dropdown when clicking outside
    document.addEventListener("click", (e) => {
      if (
        !e.target.closest("#search") &&
        !e.target.closest("#searchSuggestions")
      ) {
        suggestionsDropdown.classList.remove("active");
      }
    });

    // Allow Enter key to submit form
    searchInput.addEventListener("keypress", (e) => {
      if (e.key === "Enter") {
        document.getElementById("searchForm")?.submit();
      }
    });
  }
})();
