let token = localStorage.getItem("soa_token") || "";
let currentUser = localStorage.getItem("soa_user") || "";
let products = [];
let cart = [];

const alertBox = document.getElementById("alertBox");
const usernameInput = document.getElementById("usernameInput");
const passwordInput = document.getElementById("passwordInput");
const loginBtn = document.getElementById("loginBtn");
const logoutBtn = document.getElementById("logoutBtn");
const userStatus = document.getElementById("userStatus");

function showAlert(message, isError = false) {
  alertBox.textContent = message;
  alertBox.className = "alert " + (isError ? "err" : "ok");
  setTimeout(() => alertBox.classList.add("hidden"), 4500);
}

function formatMoney(value) {
  return Number(value || 0).toLocaleString("vi-VN");
}

function updateAuthUI() {
  if (token) {
    usernameInput.classList.add("hidden");
    passwordInput.classList.add("hidden");
    loginBtn.classList.add("hidden");
    logoutBtn.classList.remove("hidden");
    userStatus.textContent = "Đã đăng nhập: " + (currentUser || "admin");
  } else {
    usernameInput.classList.remove("hidden");
    passwordInput.classList.remove("hidden");
    loginBtn.classList.remove("hidden");
    logoutBtn.classList.add("hidden");
    userStatus.textContent = "Chưa đăng nhập";
  }
}

async function apiFetch(url, options = {}) {
  const headers = { "Content-Type": "application/json", ...(options.headers || {}) };
  if (token) {
    headers["Authorization"] = "Bearer " + token;
  }
  const res = await fetch(url, { ...options, headers });
  const text = await res.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = { message: text };
  }
  if (!res.ok) {
    throw new Error((data && data.message) || ("Lỗi HTTP " + res.status));
  }
  return data;
}

loginBtn.addEventListener("click", async () => {
  try {
    const data = await apiFetch("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({
        userName: usernameInput.value.trim(),
        password: passwordInput.value
      })
    });
    token = data.token;
    currentUser = data.userName;
    localStorage.setItem("soa_token", token);
    localStorage.setItem("soa_user", currentUser);
    updateAuthUI();
    showAlert("Đăng nhập thành công");
    await loadAll();
  } catch (err) {
    showAlert(err.message, true);
  }
});

logoutBtn.addEventListener("click", () => {
  token = "";
  currentUser = "";
  cart = [];
  localStorage.removeItem("soa_token");
  localStorage.removeItem("soa_user");
  updateAuthUI();
  renderCart();
  showAlert("Đã đăng xuất");
});

document.querySelectorAll(".tab").forEach((btn) => {
  btn.addEventListener("click", async () => {
    document.querySelectorAll(".tab").forEach((b) => b.classList.remove("active"));
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.add("hidden"));
    btn.classList.add("active");
    document.getElementById("tab-" + btn.dataset.tab).classList.remove("hidden");
    if (token) {
      if (btn.dataset.tab === "shop") await loadProducts();
      if (btn.dataset.tab === "orders") await loadOrders();
      if (btn.dataset.tab === "reports") await loadReports();
    }
  });
});

document.getElementById("toggleAddProductBtn").addEventListener("click", () => {
  document.getElementById("addProductForm").classList.toggle("hidden");
});

document.getElementById("addProductForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  try {
    await apiFetch("/api/products", {
      method: "POST",
      body: JSON.stringify({
        name: document.getElementById("prodName").value.trim(),
        description: document.getElementById("prodDesc").value.trim(),
        price: Number(document.getElementById("prodPrice").value),
        quantity: Number(document.getElementById("prodQty").value)
      })
    });
    e.target.reset();
    e.target.classList.add("hidden");
    showAlert("Đã thêm sản phẩm mới");
    await loadProducts();
  } catch (err) {
    showAlert(err.message, true);
  }
});

document.getElementById("reloadProductsBtn").addEventListener("click", loadProducts);
document.getElementById("reloadOrdersBtn").addEventListener("click", loadOrders);
document.getElementById("reloadReportsBtn").addEventListener("click", loadReports);
document.getElementById("clearCartBtn").addEventListener("click", () => {
  cart = [];
  renderCart();
});
document.getElementById("closeDetailBtn").addEventListener("click", () => {
  document.getElementById("detailPanel").classList.add("hidden");
});

async function loadProducts() {
  const tbody = document.getElementById("productTableBody");
  if (!token) {
    tbody.innerHTML = '<tr><td colspan="5" class="empty">Đăng nhập để tải sản phẩm</td></tr>';
    return;
  }
  try {
    products = await apiFetch("/api/products");
    if (!products || products.length === 0) {
      tbody.innerHTML = '<tr><td colspan="5" class="empty">Chưa có sản phẩm nào</td></tr>';
      return;
    }
    tbody.innerHTML = products.map((p) => `
      <tr>
        <td>${p.id}</td>
        <td><strong>${p.name}</strong><br><small>${p.description || ""}</small></td>
        <td>${formatMoney(p.price)}</td>
        <td>${p.quantity}</td>
        <td>
          <input type="number" class="qty-input" id="qty-${p.id}" value="1" min="1" max="${p.quantity}">
          <button class="btn primary" onclick="addToCart(${p.id})" ${p.quantity <= 0 ? "disabled" : ""}>Thêm</button>
        </td>
      </tr>
    `).join("");
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="5" class="empty">${err.message}</td></tr>`;
  }
}

window.addToCart = function (productId) {
  const product = products.find((p) => p.id === productId);
  if (!product) return;
  const qtyEl = document.getElementById("qty-" + productId);
  const qty = Math.max(1, Number(qtyEl ? qtyEl.value : 1));
  const existing = cart.find((c) => c.productId === productId);
  const newQty = (existing ? existing.quantity : 0) + qty;
  if (newQty > product.quantity) {
    showAlert("Số lượng vượt quá tồn kho hiện tại", true);
    return;
  }
  if (existing) {
    existing.quantity = newQty;
  } else {
    cart.push({
      productId: product.id,
      name: product.name,
      unitPrice: product.price,
      quantity: qty
    });
  }
  renderCart();
};

window.removeFromCart = function (productId) {
  cart = cart.filter((c) => c.productId !== productId);
  renderCart();
};

function renderCart() {
  const tbody = document.getElementById("cartTableBody");
  const totalEl = document.getElementById("cartTotal");
  if (cart.length === 0) {
    tbody.innerHTML = '<tr><td colspan="4" class="empty">Chưa có sản phẩm trong giỏ</td></tr>';
    totalEl.textContent = "0";
    return;
  }
  let total = 0;
  tbody.innerHTML = cart.map((item) => {
    const lineTotal = item.quantity * item.unitPrice;
    total += lineTotal;
    return `
      <tr>
        <td>${item.name}</td>
        <td>${item.quantity}</td>
        <td>${formatMoney(lineTotal)}</td>
        <td><button class="btn danger" onclick="removeFromCart(${item.productId})">Xóa</button></td>
      </tr>
    `;
  }).join("");
  totalEl.textContent = formatMoney(total);
}

document.getElementById("checkoutForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (cart.length === 0) {
    showAlert("Vui lòng chọn ít nhất một sản phẩm", true);
    return;
  }
  const mode = e.submitter && e.submitter.dataset.mode === "complete";
  try {
    const payload = {
      customerName: document.getElementById("customerName").value.trim(),
      customerEmail: document.getElementById("customerEmail").value.trim(),
      autoComplete: mode,
      costRate: Number(document.getElementById("costRate").value || 0.7),
      items: cart.map((c) => ({ productId: c.productId, quantity: c.quantity }))
    };
    await apiFetch("/api/checkout", {
      method: "POST",
      body: JSON.stringify(payload)
    });
    cart = [];
    renderCart();
    e.target.reset();
    document.getElementById("costRate").value = "0.7";
    showAlert(mode ? "Đặt hàng, hoàn thành và tạo báo cáo thành công" : "Tạo đơn hàng thành công");
    await loadAll();
  } catch (err) {
    showAlert(err.message, true);
  }
});

async function loadOrders() {
  const tbody = document.getElementById("orderTableBody");
  if (!token) return;
  try {
    const orders = await apiFetch("/api/orders");
    if (!orders || orders.length === 0) {
      tbody.innerHTML = '<tr><td colspan="7" class="empty">Chưa có đơn hàng nào</td></tr>';
      return;
    }
    tbody.innerHTML = orders.map((o) => {
      const itemsText = (o.orderItems || [])
        .map((i) => `${i.productName} x${i.quantity}`)
        .join(", ");
      const actionBtn = o.status === "pending"
        ? `<button class="btn success" onclick="completeOrder(${o.id})">Hoàn thành & Báo cáo</button>`
        : "-";
      return `
        <tr>
          <td>${o.id}</td>
          <td>${o.customerName}</td>
          <td>${o.customerEmail}</td>
          <td>${itemsText || "-"}</td>
          <td>${formatMoney(o.totalAmount)}</td>
          <td><span class="badge ${o.status}">${o.status}</span></td>
          <td>${actionBtn}</td>
        </tr>
      `;
    }).join("");
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="7" class="empty">${err.message}</td></tr>`;
  }
}

window.completeOrder = async function (orderId) {
  try {
    const rate = Number(document.getElementById("costRate").value || 0.7);
    await apiFetch(`/api/orders/${orderId}/complete`, {
      method: "PUT",
      body: JSON.stringify({ costRate: rate })
    });
    showAlert(`Đã hoàn thành đơn hàng #${orderId} và tạo báo cáo`);
    await loadAll();
  } catch (err) {
    showAlert(err.message, true);
  }
};

async function loadReports() {
  if (!token) return;
  const orderBody = document.getElementById("orderReportTableBody");
  const prodBody = document.getElementById("productReportTableBody");
  try {
    const [orderReports, productReports] = await Promise.all([
      apiFetch("/api/reports/orders"),
      apiFetch("/api/reports/products")
    ]);

    const rev = orderReports.reduce((s, r) => s + Number(r.totalRevenue || 0), 0);
    const cost = orderReports.reduce((s, r) => s + Number(r.totalCost || 0), 0);
    const profit = orderReports.reduce((s, r) => s + Number(r.totalProfit || 0), 0);

    document.getElementById("sumOrderCount").textContent = orderReports.length;
    document.getElementById("sumRevenue").textContent = formatMoney(rev);
    document.getElementById("sumCost").textContent = formatMoney(cost);
    document.getElementById("sumProfit").textContent = formatMoney(profit);

    if (orderReports.length === 0) {
      orderBody.innerHTML = '<tr><td colspan="8" class="empty">Chưa có báo cáo đơn hàng</td></tr>';
    } else {
      orderBody.innerHTML = orderReports.map((r) => `
        <tr>
          <td>${r.id}</td>
          <td>#${r.orderId}</td>
          <td>${r.customerName || "-"}</td>
          <td>${r.orderStatus || "-"}</td>
          <td>${formatMoney(r.totalRevenue)}</td>
          <td>${formatMoney(r.totalCost)}</td>
          <td>${formatMoney(r.totalProfit)}</td>
          <td><button class="btn secondary" onclick="viewOrderReport(${r.id})">Xem</button></td>
        </tr>
      `).join("");
    }

    if (productReports.length === 0) {
      prodBody.innerHTML = '<tr><td colspan="9" class="empty">Chưa có báo cáo sản phẩm</td></tr>';
    } else {
      prodBody.innerHTML = productReports.map((r) => `
        <tr>
          <td>${r.id}</td>
          <td>#${r.productId}</td>
          <td>${r.productName || "-"}</td>
          <td>${r.stockQuantity ?? "-"}</td>
          <td>${r.totalSold}</td>
          <td>${formatMoney(r.revenue)}</td>
          <td>${formatMoney(r.cost)}</td>
          <td>${formatMoney(r.profit)}</td>
          <td><button class="btn secondary" onclick="viewProductReport(${r.id})">Xem</button></td>
        </tr>
      `).join("");
    }
  } catch (err) {
    showAlert(err.message, true);
  }
}

window.viewOrderReport = async function (id) {
  try {
    const data = await apiFetch(`/api/reports/orders/${id}`);
    showDetail(`Chi tiết báo cáo đơn hàng #${id}`, data);
  } catch (err) {
    showAlert(err.message, true);
  }
};

window.viewProductReport = async function (id) {
  try {
    const data = await apiFetch(`/api/reports/products/${id}`);
    showDetail(`Chi tiết báo cáo sản phẩm #${id}`, data);
  } catch (err) {
    showAlert(err.message, true);
  }
};

function showDetail(title, data) {
  document.getElementById("detailTitle").textContent = title;
  document.getElementById("detailContent").textContent = JSON.stringify(data, null, 2);
  document.getElementById("detailPanel").classList.remove("hidden");
}

async function loadAll() {
  if (!token) return;
  await Promise.all([loadProducts(), loadOrders(), loadReports()]);
}

updateAuthUI();
if (token) {
  loadAll();
}
