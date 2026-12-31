#!/bin/sh
set -e

if ! getent group obxodka >/dev/null 2>&1; then
  if command -v groupadd >/dev/null 2>&1; then
    groupadd --system obxodka || true
  fi
fi

if [ -n "${SUDO_USER:-}" ] && [ "${SUDO_USER}" != "root" ] && getent group obxodka >/dev/null 2>&1; then
  if command -v usermod >/dev/null 2>&1; then
    usermod -aG obxodka "${SUDO_USER}" || true
  fi
fi

if command -v systemctl >/dev/null 2>&1 && [ -f /usr/lib/systemd/system/obxodkad.service ]; then
  systemctl daemon-reload || true
  if [ -x /usr/lib/obxodka-desktop/obxodkad ]; then
    systemctl enable --now obxodkad.service || true
  fi
fi

if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q /usr/share/applications || true
fi

if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true
fi
