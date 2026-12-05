namespace Klyroo.Docs.Site.Content;

/// <summary>
/// The script behind the "Copy" button of a code block, of the copy button of a <c>KlyCodeBlock</c> (whose own handler needs an interactive render mode these static pages do not have), and of any button with a <c>data-copy</c> attribute (the install chip of the home page). It is a few lines of plain JavaScript that listen for clicks on the whole page, so it works
/// on pages that are only HTML (no circuit, no WebAssembly) and on content that arrives later. Put it once in the document, for example
/// <c>&lt;script&gt;@((MarkupString)CodeCopy.Script)&lt;/script&gt;</c>; a site with a Content-Security-Policy gives it a nonce or serves it as a file instead.
/// </summary>
public static class CodeCopy
{
    public const string Script = """
        (() => {
          const timers = new WeakMap();
          const fallback = (text) => {
            const area = document.createElement("textarea");
            area.value = text;
            area.setAttribute("readonly", "");
            area.style.position = "fixed";
            area.style.opacity = "0";
            document.body.appendChild(area);
            area.select();
            const ok = document.execCommand("copy");
            area.remove();
            if (!ok) throw new Error("copy failed");
          };
          // The clipboard API needs a secure context and, in some browsers, a permission; the old way works on a click everywhere.
          const copy = async (text) => {
            try {
              await navigator.clipboard.writeText(text);
            } catch {
              fallback(text);
            }
          };
          // The code of a KlyCodeBlock: one span per line when it numbers or emphasizes lines (the numbers are drawn by CSS, not in the text), else the plain code.
          const klyCode = (block) => {
            const lines = block.querySelectorAll('[data-slot="code-line"]');
            if (lines.length) return Array.from(lines, (line) => (line.textContent || "").replace(/\n$/, "")).join("\n");
            const code = block.querySelector('[data-slot="code-value"] code');
            return code ? (code.textContent || "").replace(/\n$/, "") : null;
          };
          // A button copies the code of its block ([data-code-copy], or the copy button of a KlyCodeBlock) or the text it carries ([data-copy]), and says so for two seconds.
          document.addEventListener("click", async (event) => {
            const button = event.target instanceof Element ? event.target.closest('[data-code-copy], [data-copy], [data-slot="code-copy"]') : null;
            if (!button) return;
            const kly = button.matches('[data-slot="code-copy"]') ? button.closest('[data-slot="code-block"]') : null;
            const block = button.closest(".code-block");
            const code = block && block.querySelector("pre code");
            const text = button.hasAttribute("data-copy") ? button.getAttribute("data-copy") : kly ? klyCode(kly) : code && (code.textContent || "").replace(/\n$/, "");
            if (text === null || text === undefined) return;
            const status = block ? block.querySelector(".code-copy-status") : button.querySelector(".copy-status");
            const label = button.querySelector(".code-copy-label");
            // A KlyCodeBlock button has only an icon: its accessible name says "Copied", the way the label of the other buttons does.
            const named = kly && !label;
            const idle = button.getAttribute("data-idle") || (label && label.textContent) || (named && button.getAttribute("aria-label")) || "Copy";
            button.setAttribute("data-idle", idle);
            let message = "Copied";
            try {
              await copy(text);
              button.setAttribute("data-copied", "");
            } catch {
              message = "Copy failed";
            }
            button.focus();
            if (label) label.textContent = message;
            if (named) button.setAttribute("aria-label", message);
            if (status) status.textContent = message;
            clearTimeout(timers.get(button));
            timers.set(button, setTimeout(() => {
              button.removeAttribute("data-copied");
              if (label) label.textContent = idle;
              if (named) button.setAttribute("aria-label", idle);
              if (status) status.textContent = "";
            }, 2000));
          });
        })();
        """;
}
