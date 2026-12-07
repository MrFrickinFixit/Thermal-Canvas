# Thermal Canvas user guide

See the [README](README.md) for installation, build, and release packaging instructions.

## Create or open a label

1. Choose **New from wizard** to select a stock size, printer DPI, and starter layout. For a custom size, enter inches, millimeters, or dots. Choose **Create label** to open the design as editable ZPL.
2. Choose **Open ZPL** to load a `.zpl` or `.prn` file, or paste ZPL into the editor. Each label starts with `^XA` and ends with `^XZ`.
3. Set the preview **DPI** to match the printer. To change stock size, open **Properties → Label**, enter width and height, and choose **Apply size**. This updates the active label's `^PW` and `^LL` commands. Use **Previous** and **Next** when the file contains multiple labels.

Use **Save** or **Save as** to keep the editable ZPL. For output with the current variable values, use **Print to file**.

## Design on the canvas

- Open **Toolbox**, pick a text, shape, line, barcode, or image tool, then click the label to place it. **Image / logo** converts the selected image to a one-bit graphic and embeds it as ASCII `^GFA` data.
- Click a field to select it and highlight the matching source. **Go to source** moves keyboard focus to the editor. Use **Properties → Field** to edit position, content, and supported command parameters, then choose **Apply field changes**.
- Drag a field to move it. Use the corner handle to resize a supported shape or image. **Grid** shows guides, and **Snap** aligns placement and movement to the configured step. Hold **Alt** while dragging to bypass snapping.
- **Shift-click** to select additional fields. **Align** uses the first selected field as the reference for a group, or the label edges for a single field. Use **Space X** or **Space Y** to distribute three or more selected fields.
- **Commands** opens the searchable reference. Select an entry or place the editor caret on a recognized command to see its syntax.
- **Fit** keeps the full label in view as the preview resizes. **100%** shows one screen unit per printer dot. These controls affect the preview scale.

### Canvas shortcuts

| Shortcut | Action |
| --- | --- |
| Arrow keys | Nudge the selected field by one dot |
| Shift + arrow keys | Nudge by ten dots |
| Shift + click | Add or remove a field from the selection |
| Ctrl+D | Duplicate a supported field |
| Delete | Delete a supported field |
| Ctrl+Z / Ctrl+Y | Undo / redo |
| Esc | Exit field placement mode |

## Use template variables

Put a placeholder such as `{{SERIAL}}` in `^FD` field data, or choose a target in **Properties → Variables**, enter a name, and choose **Insert variable**. A name starts with an ASCII letter or underscore and may contain digits, periods, and hyphens. Names are case sensitive.

Enter data under **Variable values**. The same name supplies the same value throughout the document. Values must be single-line and cannot contain ZPL command markers `^` or `~`. Fields with `^FH` still interpret hex escapes. Fill every variable before printing or exporting.

Saving the ZPL preserves the placeholders. Entered values belong to the open document and clear when you open or create a different document.

## Print or save output

| Destination | What happens |
| --- | --- |
| **Windows queue** | Select an installed ZPL-compatible printer. Thermal Canvas sends the full resolved ZPL as a RAW job. |
| **Direct IP** | Enter the IP address and raw-print port, usually **9100**. **Connect** checks the socket and shows its status. **Print ZPL** uses the open connection or opens one automatically, then closes it to finish the job. |
| **Microsoft Print to PDF** | Select it under **Windows queue** and choose **Save PDF**. Thermal Canvas opens Save As and renders a PDF locally. |
| **Windows file-output queue** | Choose **Save print file** to save resolved ZPL or PRN. |
| **Print to file** | Open Save As and choose PDF, ZPL, or PRN. PDF produces one page per label at its configured physical size. ZPL and PRN contain resolved printer commands. |

Thermal Canvas saves the print destination, printer queue, IP address, and port on a normal close. The workspace layout and preview zoom are also restored on startup. Settings are stored under `%LOCALAPPDATA%\Thermal Canvas\`.

### Direct IP Connection History

When using **Direct IP** mode, Thermal Canvas saves recently used connections for quick access:

- **New**: Click **New** to open the connection dialog and add a new IP address and port.
- **Edit**: Click **Edit** to modify the currently selected connection's IP address or port.
- **Connection history**: The dropdown displays up to 20 recent connections, with the most recently used shown first.
- **History persistence**: Saved connections survive application restarts and are stored in `%LOCALAPPDATA%\Thermal Canvas\ip_history.json`.

## Troubleshooting

- **The layout is the wrong size.** Check the DPI and the label's **Width** and **Height** in **Properties → Label**. Existing `^PW` and `^LL` values determine the preview's dot dimensions.
- **Direct IP shows a connection error.** Verify the printer's IP address, that raw TCP printing is enabled on the chosen port, and that the printer is reachable from the Windows machine.
- **The job was sent but the printer is idle.** Check the Windows queue or the printer's media, pause, and error indicators. A successful TCP send or spooler submission confirms transport, while the printer determines the physical result.
- **A barcode has a placeholder or PDF export reports an unsupported command.** The PDF renderer uses the local preview engine. It can draw common text, shapes, ASCII graphics, and supported Code 128 and Code 39 data. Use raw ZPL output or a compatible printer to send QR codes and other commands the preview cannot draw.
- **A PDF from an older build won't open.** Recreate it with **Print to file → PDF** or **Microsoft Print to PDF → Save PDF**. Earlier builds could send raw ZPL to the PDF queue.
