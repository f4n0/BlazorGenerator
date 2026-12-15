import * as fluentUI from "../Microsoft.FluentUI.AspNetCore.Components/Microsoft.FluentUI.AspNetCore.Components.lib.module.js";

export const beforeStart = fluentUI.beforeStart;
export const beforeWebStart = fluentUI.beforeWebStart;
export const beforeServerStart = fluentUI.beforeServerStart;
export const beforeWebAssemblyStart = fluentUI.beforeWebAssemblyStart;

function initialize() {
  window.scrollToEnd = element => {
    if (element) element.scrollTop = element.scrollHeight;
  };

  window.blazorEngineFocusGrid = (target, alternate, viewport) => {
    const element = document.getElementById(target) ?? document.getElementById(alternate) ?? viewport;
    element?.focus({ preventScroll: true });
  };

  const shiftGrids = new WeakMap();
  window.blazorEngineRegisterGridShift = (grid, callback) => {
    if (!grid || shiftGrids.has(grid)) return;
    const listeners = new AbortController();
    const options = { capture: true, signal: listeners.signal };
    shiftGrids.set(grid, listeners);

    const rowId = event => {
      if (!event.shiftKey || event.button !== 0 || !(event.target instanceof Element)) return null;
      const cell = event.target.closest('td:not([col-select="true"]):not(.datagrid-actions-column)');
      if (!cell?.closest('.datagrid-table-wrapper') || cell.closest('.datagrid-container') !== grid) return null;
      for (const target of event.composedPath()) {
        if (target === cell) break;
        if (target instanceof Element && (target.isContentEditable || target.matches('input, textarea, select, button, fluent-button, fluent-checkbox, [role="button"], [role="checkbox"]'))) return null;
      }
      const prefix = 'datagrid-item-';
      return [...cell.parentElement.classList].find(name => name.startsWith(prefix))?.slice(prefix.length);
    };

    // The browser extends text selection on mousedown, before the click reaches Blazor.
    grid.addEventListener('mousedown', event => {
      if (rowId(event)) event.preventDefault();
    }, options);

    grid.addEventListener('click', event => {
      const id = rowId(event);
      if (!id || event.ctrlKey) return;
      event.preventDefault();
      event.stopPropagation();
      void callback.invokeMethodAsync('SelectGridRangeAsync', id);
    }, options);
  };

  window.blazorEngineUnregisterGridShift = grid => {
    shiftGrids.get(grid)?.abort();
    shiftGrids.delete(grid);
  };

  const logViewports = new WeakMap();
  window.blazorEngineFollowLog = (viewport, jumpButton, jump) => {
    if (!viewport || !jumpButton) return;
    let state = logViewports.get(viewport);
    if (!state) {
      state = { following: true, scheduled: false };
      logViewports.set(viewport, state);
      viewport.addEventListener("scroll", () => {
        state.following = viewport.scrollHeight - viewport.clientHeight - viewport.scrollTop <= 8;
        jumpButton.hidden = state.following;
      }, { passive: true });
    }

    if (jump) {
      state.following = true;
      viewport.focus({ preventScroll: true });
      jumpButton.hidden = true;
    }
    if (!state.following || state.scheduled) return;
    state.scheduled = true;
    window.requestAnimationFrame(() => {
      state.scheduled = false;
      if (state.following && viewport.isConnected) viewport.scrollTop = viewport.scrollHeight;
    });
  };

  window.downloadFileFromStream = async (fileName, contentStreamReference) => {
    const arrayBuffer = await contentStreamReference.arrayBuffer();
    const url = URL.createObjectURL(new Blob([arrayBuffer]));
    const anchor = document.createElement("a");
    try {
      anchor.href = url;
      anchor.download = fileName ?? "";
      anchor.click();
    } finally {
      anchor.remove();
      URL.revokeObjectURL(url);
    }
  };
}

export function afterStarted(blazor) {
  fluentUI.afterStarted(blazor);
  initialize();
}

export function afterWebStarted(blazor) {
  fluentUI.afterWebStarted(blazor);
  initialize();
}

export function afterServerStarted(blazor) {
  fluentUI.afterServerStarted(blazor);
  initialize();
}

export function afterWebAssemblyStarted(blazor) {
  fluentUI.afterWebAssemblyStarted(blazor);
  initialize();
}
