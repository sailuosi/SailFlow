/**
 * Shared designer core for sailflow samples/demos.
 * Canvas: vue-bpmn. Host pages/API stay in each demo.
 */
export { BpmnModeler, useDiagramStore, importXml, exportXml, createDiagramStore } from './vue-bpmn/vue';
export type { ProcessDesignerEngine, DesignerAlignDir } from './designer/engine';
export { alignDirToMode } from './designer/engine';

export { EMPTY_BPMN_XML } from './bpmn/emptyBpmn';
