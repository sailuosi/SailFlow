/**
 * Lite stub for miniapi (vue-bpmn path): avoid pulling bpmn-js createModeler graph.
 * Toolbar only needs EMPTY_BPMN_XML + a structural type for legacy modeler prop.
 */
export { EMPTY_BPMN_XML } from '../bpmn/emptyBpmn';

export type SailBpmnModeler = {
  get: (name: string) => unknown;
  importXML: (xml: string) => Promise<{ warnings?: unknown }>;
  saveXML: (opts?: object) => Promise<{ xml: string }>;
  saveSVG: (opts?: object) => Promise<{ svg: string }>;
  destroy: () => void;
};
