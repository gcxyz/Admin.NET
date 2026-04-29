<template>
  <div class="report-preview-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>{{ reportName }}</span>
          <div>
            <el-button type="primary" @click="handleQuery" :disabled="loading">查询</el-button>
            <el-button @click="resetAllParams">重置</el-button>
            <el-button type="success" @click="exportCurrentPage" :disabled="reportData.length === 0">导出当前页</el-button>
            <el-button type="primary" @click="exportAll" :loading="exportLoading">导出全部</el-button>
            <el-button @click="goBack">报表列表</el-button>
          </div>
        </div>
      </template>

      <!-- 查询条件区域：参数配置查询 + 字段配置查询 -->
      <div class="params-container" v-if="allQueryFields">
        <el-form :model="fieldQueryValues" label-width="100px">
          <el-row :gutter="20">
            <!-- 参数配置查询条件 -->
            <el-col :span="6" v-for="(param, index) in queryParamList" :key="'param-' + index">
              <el-form-item :label="param.displayName || param.name">
                <el-input v-model="paramValues[param.name]" v-if="param.controlType === 'input'" placeholder="请输入" :disabled="param.lockRange" />
                <el-select v-model="paramValues[param.name]" v-else-if="param.controlType === 'select' && !param.optionsSql" placeholder="请选择" style="width: 100%" clearable filterable :disabled="param.lockRange">
                  <template v-if="param.dictConfig">
                    <el-option
                      v-for="option in getDictOptions(param.dictConfig)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                  <template v-else>
                    <el-option
                      v-for="option in parseFieldOptions(param.options)"
                      :key="option.value"
                      :label="option.label"
                      :value="option.value"
                    />
                  </template>
                </el-select>
                <!-- 参数配置有optionsSql时使用popover搜索面板 -->
                <template v-else-if="param.controlType === 'select' && param.optionsSql">
                  <div class="global-search-wrapper" style="position: relative; width: 100%;" :ref="(el) => { searchTriggerRefs[param.name] = el; }">
                    <div class="global-search-trigger-input" :class="{ 'is-disabled': param.lockRange }" @click="() => showParamGlobalPopover(param)">
                      <span class="global-search-trigger-text" :class="{ 'has-value': paramValues[param.name] }">
                        {{ getParamSelectLabel(param.name, param.optionsSql) || '点击搜索' }}
                      </span>
                      <span class="global-search-trigger-icons">
                        <el-icon v-if="paramValues[param.name]" style="cursor: pointer; margin-right: 4px;" @click.stop="() => { paramValues[param.name] = ''; paramSelectLabelMap[param.name] = ''; closeParamGlobalPopover(param); }"><CircleClose /></el-icon>
                        <el-icon><Search /></el-icon>
                      </span>
                    </div>
                  </div>
                  <teleport to="body">
                    <div
                      v-show="paramGlobalPopoverVisible[param.name]"
                      :class="'param-global-search-popover-panel panel-' + param.name.replace(/[.\s@]/g, '_')"
                      :style="getParamPopoverStyle(param.name)"
                      @mousedown.stop
                    >
                      <div class="global-search-popover-header">
                        <el-form :inline="true" style="margin-bottom: 0;">
                          <el-form-item>
                            <input
                              v-model="paramGlobalSearchKeywordMap[param.name]"
                              class="el-input__inner"
                              placeholder=""
                              style="width: 200px; height: 32px; line-height: 32px; padding: 0 10px; border: 1px solid #dcdfe6; border-radius: 4px; outline: none;"
                              @keyup.enter="() => executeParamGlobalSearch(param)"
                              tabindex="0"
                            />
                          </el-form-item>
                          <el-form-item>
                            <el-button type="primary" size="small" @click="() => executeParamGlobalSearch(param)">搜索</el-button>
                            <el-button type="text" size="small" @click="() => closeParamGlobalPopover(param)">清除</el-button>
                          </el-form-item>
                        </el-form>
                      </div>
                      <el-table
                        :data="paramGlobalSearchResultsMap[param.name] || []"
                        border
                        stripe
                        style="width: 100%; cursor: pointer;"
                        max-height="350"
                        highlight-current-row
                        @row-click="(row) => handleParamGlobalRowSelect(row, param)"
                      >
                        <el-table-column
                          v-for="col in (paramGlobalSearchColumnsMap[param.name] || [])"
                          :key="col"
                          :prop="col"
                          :label="col"
                          show-overflow-tooltip
                        />
                      </el-table>
                      <div v-if="!(paramGlobalSearchResultsMap[param.name] || []).length && !paramGlobalSearchLoadingMap[param.name]" style="text-align: center; padding: 20px; color: #999;">请输入关键词后点击搜索</div>
                    </div>
                  </teleport>
                </template>
                <el-date-picker
                  v-else-if="param.controlType === 'date'"
                  v-model="paramValues[param.name]"
                  type="date"
                  placeholder="选择日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  :disabled="param.lockRange"
                />
                <el-date-picker
                  v-else-if="param.controlType === 'dateRange'"
                  v-model="paramValues[param.name]"
                  type="daterange"
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  unlink-panels
                  :shortcuts="dateShortcuts"
                  :disabled="param.lockRange"
                  @change="(val) => onDateRangeChange(val, param, 'param')"
                />
                <el-input-number v-else-if="param.controlType === 'number'" v-model="paramValues[param.name]" :controls="false" style="width: 100%" :disabled="param.lockRange" />
              </el-form-item>
            </el-col>
            <!-- 字段配置查询条件 -->
            <el-col :span="6" v-for="(field, index) in queryFields" :key="'field-' + index">
              <el-form-item :label="field.fieldText || field.fieldName">
                <el-input v-model="fieldQueryValues[field.fieldName]" v-if="field.type === 'input'" placeholder="请输入" :disabled="field.lockRange" />
                <template v-else-if="field.type === 'select'">
                  <el-select v-if="field.dictConfig" :key="'dict-' + field.fieldName" v-model="fieldQueryValues[field.fieldName]" placeholder="请选择" style="width: 100%" clearable filterable :disabled="field.lockRange">
                    <el-option v-for="option in getDictOptions(field.dictConfig)" :key="option.value" :label="option.label" :value="option.value" />
                  </el-select>
                  <div class="global-search-wrapper" style="position: relative; width: 100%;" :ref="(el) => { searchTriggerRefs[field.fieldName] = el; }">
                    <div class="global-search-trigger-input" :class="{ 'is-disabled': field.lockRange }" @click="() => showGlobalPopover(field)">
                      <span class="global-search-trigger-text" :class="{ 'has-value': fieldQueryValues[field.fieldName] }">
                        {{ getFieldSelectLabel(field.fieldName) || '点击搜索' }}
                      </span>
                      <span class="global-search-trigger-icons">
                        <el-icon v-if="fieldQueryValues[field.fieldName]" style="cursor: pointer; margin-right: 4px;" @click.stop="() => { fieldQueryValues[field.fieldName] = ''; fieldSelectLabelMap[field.fieldName] = ''; closeGlobalPopover(field); }"><CircleClose /></el-icon>
                        <el-icon><Search /></el-icon>
                      </span>
                    </div>
                  </div>
                  <teleport to="body">
                    <div
                      v-show="globalPopoverVisible[field.fieldName]"
                      :class="'global-search-popover-panel panel-' + field.fieldName"
                      :style="getPopoverStyle(field)"
                      @mousedown.stop
                    >
                      <div class="global-search-popover-header">
                        <el-form :inline="true" style="margin-bottom: 0;">
                          <el-form-item>
                            <input
                              ref="popoverInputRef"
                              v-model="globalSearchKeywordMap[field.fieldName]"
                              class="el-input__inner"
                              placeholder=""
                              style="width: 200px; height: 32px; line-height: 32px; padding: 0 10px; border: 1px solid #dcdfe6; border-radius: 4px; outline: none;"
                              @keyup.enter="() => executeGlobalSearchByField(field)"
                              tabindex="0"
                            />
                          </el-form-item>
                          <el-form-item>
                            <el-button type="primary" size="small" @click="() => executeGlobalSearchByField(field)">搜索</el-button>
                            <el-button type="text" size="small" @click="() => closeGlobalPopover(field)">清除</el-button>
                          </el-form-item>
                        </el-form>
                      </div>
                      <el-table
                        :data="globalSearchResultsMap[field.fieldName] || []"
                        border
                        stripe
                        style="width: 100%"
                        max-height="350"
                        highlight-current-row
                        @row-click="(row) => handleGlobalRowSelect(row, field)"
                      >
                        <el-table-column
                          v-for="col in (globalSearchColumnsMap[field.fieldName] || [])"
                          :key="col"
                          :prop="col"
                          :label="col"
                          show-overflow-tooltip
                        />
                      </el-table>
                      <div v-if="!(globalSearchResultsMap[field.fieldName] || []).length && !globalSearchLoadingMap[field.fieldName]" style="text-align: center; padding: 20px; color: #999;">请输入关键词后点击搜索</div>
                    </div>
                  </teleport>
                </template>
                <el-date-picker
                  v-else-if="field.type === 'date'"
                  v-model="fieldQueryValues[field.fieldName]"
                  type="date"
                  placeholder="选择日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  :disabled="field.lockRange"
                />
                <el-date-picker
                  v-else-if="field.type === 'dateRange'"
                  v-model="fieldQueryValues[field.fieldName]"
                  type="daterange"
                  range-separator="至"
                  start-placeholder="开始日期"
                  end-placeholder="结束日期"
                  style="width: 100%"
                  value-format="YYYY-MM-DD"
                  unlink-panels
                  :shortcuts="dateShortcuts"
                  :disabled="field.lockRange"
                  :clearable="!field.defaultRange"
                  @change="(val) => onDateRangeChange(val, field, 'field')"
                />
                <div v-else-if="field.type === 'number'" style="display: flex; gap: 8px; width: 100%">
                  <el-select v-model="fieldQueryOperators[field.fieldName]" placeholder="操作符" style="width: 50px" :disabled="field.lockRange">
                    <el-option label="=" value="=" />
                    <el-option label=">" value=">" />
                    <el-option label=">=" value=">=" />
                    <el-option label="<" value="<" />
                    <el-option label="<=" value="<=" />
                  </el-select>
                  <el-input-number v-model="fieldQueryValues[field.fieldName]" :controls="false" style="flex: 1; width: 100%" :disabled="field.lockRange" />
                </div>
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>
      </div>

      <!-- 报表结果区域 -->
      <div class="result-container">
        <el-table 
        v-loading="loading" 
        :data="tableData" 
        style="width: 100%" 
        border 
        stripe 
        :summary-method="getSummaries" 
        show-summary 
        @sort-change="handleSortChange"
        :default-sort="defaultSort"
      >
          <el-table-column
            v-for="field in displayFields"
            :key="field.fieldName"
            :prop="field.fieldText || field.fieldName"
            :label="field.fieldText || field.fieldName"
            :width="field.width && field.width !== 'auto' ? field.width + 'px' : undefined"
            :min-width="field.width && field.width !== 'auto' ? undefined : 120"
            :sortable="true"
            :sort-orders="['ascending', 'descending', null]"
            show-overflow-tooltip
          >
            <template #header="{ column }">
              <div class="custom-header" style="display: inline-flex; align-items: center; gap: 4px; white-space: nowrap;">
                <span v-if="shouldShowSortLabel(field)" class="sort-icon">
                  <svg v-if="field.orderType === 'asc'" style="width: 14px; height: 14px; color: #409eff;" viewBox="0 0 1024 1024" fill="currentColor">
                    <path d="M840.5 719H530v113c0 4.4-3.6 8-8 8h-20c-4.4 0-8-3.6-8-8V719H183.5c-14.2 0-21.3-17.2-11.3-27.3l328-328.2c4.4-4.4 10-6.6 15.8-6.6 5.8 0 11.4 2.2 15.8 6.6l328 328.2c10 10.1 2.9 27.3-11.3 27.3z" />
                  </svg>
                  <svg v-else style="width: 14px; height: 14px; color: #f56c6c;" viewBox="0 0 1024 1024" fill="currentColor">
                    <path d="M840.5 305H530V192c0-4.4-3.6-8-8-8h-20c-4.4 0-8 3.6-8 8v113H183.5c-14.2 0-21.3 17.2-11.3 27.3l328 328.2c4.4 4.4 10 6.6 15.8 6.6 5.8 0 11.4-2.2 15.8-6.6l328-328.2c10-10.1 2.9-27.3-11.3-27.3z" />
                  </svg>
                </span>
                <span>{{ column.label }}</span>
              </div>
            </template>
            <template #default="{ row }">
              <span :class="{ 'total-cell': row._isSummary && field.total }">{{ getCellValue(row, field) }}</span>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-container" v-if="total > 0">
          <el-pagination
            v-model:current-page="queryParams.page"
            v-model:page-size="queryParams.pageSize"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next, jumper"
            :total="total"
            @size-change="handleSizeChange"
            @current-change="handleCurrentChange"
          />
        </div>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted, nextTick, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';
import { SysDictDataApi } from '/@/api-services/apis/sys-dict-data-api';
import { useRouter, useRoute } from 'vue-router';
import { useTagsViewRoutes } from '/@/stores/tagsViewRoutes';
import * as XLSX from 'xlsx-js-style';
import { service } from '/@/utils/request';
import { dayjs } from 'element-plus';

const router = useRouter();
const route = useRoute();
const tagsViewStore = useTagsViewRoutes();

// 获取报表ID：支持路径参数(/report/preview/123)和查询参数(/report/preview?id=123)两种格式
const getReportId = () => {
  // 先尝试从路径参数获取
  if (route.params.id) {
    return Number(route.params.id);
  }
  // 再尝试从查询参数获取
  if (route.query.id) {
    return Number(route.query.id);
  }
  // 最后尝试从路径中直接提取数字（如 /report/preview/797050150727749）
  const pathMatch = route.path.match(/\/report\/preview\/(\d+)/);
  if (pathMatch) {
    return Number(pathMatch[1]);
  }
  return 0;
};

const reportId = ref(getReportId());
const reportName = ref('报表预览');
const loading = ref(false);
const exportLoading = ref(false);

const reportData = ref<any[]>([]);
const allReportData = ref<any[]>([]);
const total = ref(0);
const currentSql = ref('');
const dataSourceId = ref(0);
const dataSourceDbType = ref(''); // 数据库类型：Oracle、SqlServer等

const queryParams = reactive({
  page: 1,
  pageSize: 10
});

// 多列排序状态：key是列名，value是排序方向'ascending'|'descending'|''
const columnSortState = reactive<Record<string, 'ascending' | 'descending' | ''>>({});
const isFirstLoad = ref(true); // 标记是否是第一次加载

const fieldList = ref<any[]>([]);

const displayFields = computed(() => {
  const fields = (fieldList.value || []).filter((field: any) => field && field.show !== false);
  // 按sort字段排序
  return fields.sort((a, b) => {
    const sortA = a.sort ? Number(a.sort) : 999;
    const sortB = b.sort ? Number(b.sort) : 999;
    return sortA - sortB;
  });
});

const queryFields = computed(() => {
  return (fieldList.value || []).filter((field: any) => field && field.query);
});

const paramList = ref<any[]>([]);

const queryParamList = computed(() => {
  return (paramList.value || []).filter((param: any) => param && param.isQueryCondition);
});

const allQueryFields = computed(() => {
  return queryParamList.value.length > 0 || queryFields.value.length > 0;
});

const paramValues = reactive<Record<string, any>>({});
const fieldQueryValues = reactive<Record<string, any>>({});
const fieldQueryOperators = reactive<Record<string, string>>({});

const dictOptionCache = reactive<Record<number, any[]>>({});
const sqlOptionCache = reactive<Record<string, any[]>>({});

// 参数全局搜索popover状态（按参数独立管理）
const paramGlobalSearchKeywordMap = reactive<Record<string, string>>({});
const paramGlobalSearchResultsMap = reactive<Record<string, any[]>>({});
const paramGlobalSearchColumnsMap = reactive<Record<string, string[]>>({});
const paramGlobalSearchLoadingMap = reactive<Record<string, boolean>>({});
const paramGlobalPopoverVisible = reactive<Record<string, boolean>>({});

// 参数选中值的显示文本缓存（第二列的值用于显示）
const paramSelectLabelMap = reactive<Record<string, string>>({});
// 字段选中值的显示文本缓存（第二列的值用于显示）
const fieldSelectLabelMap = reactive<Record<string, string>>({});

// 获取参数选中值的显示文本（返回第二列的值）
const getParamSelectLabel = (paramName: string, optionsSql: string): string => {
  return paramSelectLabelMap[paramName] || '';
};

// 获取字段选中值的显示文本（返回第二列的值）
const getFieldSelectLabel = (fieldName: string): string => {
  return fieldSelectLabelMap[fieldName] || '';
};

// 计算参数popover位置
const getParamPopoverStyle = (paramName: string): string => {
  const triggerEl = searchTriggerRefs[paramName];
  const columns = paramGlobalSearchColumnsMap[paramName] || [];
  const columnCount = columns.length;
  const minWidth = 400;
  const maxWidth = 1200;
  const perColumnWidth = 120;
  const popoverWidth = Math.min(maxWidth, Math.max(minWidth, columnCount * perColumnWidth));
  if (!triggerEl) {
    return `position: fixed; top: -9999px; left: -9999px; z-index: 99999; width: ${popoverWidth}px; background: #fff; border: 1px solid #e4e7ed; border-radius: 4px; box-shadow: 0 2px 12px 0 rgba(0,0,0,.15);`;
  }
  const rect = triggerEl.getBoundingClientRect();
  const viewportWidth = window.innerWidth;
  const rightEdge = rect.left + popoverWidth;
  let left = rect.left;
  if (rightEdge > viewportWidth - 10) {
    left = Math.max(10, viewportWidth - popoverWidth - 10);
  }
  return `position: fixed; top: ${rect.bottom + 4}px; left: ${left}px; z-index: 99999; width: ${popoverWidth}px; background: #fff; border: 1px solid #e4e7ed; border-radius: 4px; box-shadow: 0 2px 12px 0 rgba(0,0,0,.15);`;
};

// 显示参数全局搜索popover
const showParamGlobalPopover = (param: any) => {
  paramGlobalPopoverVisible[param.name] = true;
  paramGlobalSearchKeywordMap[param.name] = paramGlobalSearchKeywordMap[param.name] || '';
  setTimeout(() => {
    const el = document.querySelector('.panel-' + param.name.replace(/[.\s@]/g, '_') + ' input');
    if (el && el instanceof HTMLInputElement) {
      el.focus();
    }
  }, 150);
};

// 关闭参数全局搜索popover
const closeParamGlobalPopover = (param: any) => {
  paramGlobalPopoverVisible[param.name] = false;
  paramValues[param.name] = '';
  paramSelectLabelMap[param.name] = '';
  paramGlobalSearchKeywordMap[param.name] = '';
};

// 执行参数全局搜索
const executeParamGlobalSearch = async (param: any) => {
  const keyword = (paramGlobalSearchKeywordMap[param.name] || '').trim();
  if (!keyword) {
    ElMessage.warning('请输入搜索关键词');
    return;
  }

  if (!dataSourceId.value || !param.optionsSql) return;

  paramGlobalSearchLoadingMap[param.name] = true;
  try {
    const optionsSql = param.optionsSql.trim();
    const selectMatch = optionsSql.match(/SELECT\s+([\s\S]*?)\s+FROM/i);
    if (!selectMatch) {
      ElMessage.error('无法解析选项SQL语句');
      return;
    }

    const fields = extractSqlFields(selectMatch[1]);
    const whereFields = fields.whereFields;
    const displayFields = fields.displayFields;

    let baseSql = optionsSql.replace(/ORDER\s+BY[\s\S]*$/i, '').replace(/;$/, '').trim();
    const likeConditions = whereFields.map((fn: string) => `${fn} LIKE '%${keyword}%'`).join(' OR ');
    
    let searchSql = '';
    if (baseSql.toUpperCase().includes('WHERE')) {
      searchSql = baseSql.replace(/WHERE/i, `WHERE (${likeConditions}) AND`);
    } else {
      const fromMatch = baseSql.match(/(.*?\bFROM\b\s+[\s\S]*?)(\bWHERE\b|\bORDER\b|\bGROUP\b|\bHAVING\b|\bLIMIT\b|\bUNION\b|$)/i);
      if (fromMatch) {
        searchSql = fromMatch[1] + ' WHERE (' + likeConditions + ')' + (fromMatch[2] || '');
      } else {
        searchSql = baseSql + ' WHERE (' + likeConditions + ')';
      }
    }

    const queryRes = await service.post('/api/sysDataSource/executeSql', { sql: searchSql, dataSourceId: dataSourceId.value });
    
    if (queryRes.data.code === 200 && queryRes.data.result) {
      const result = queryRes.data.result || [];
      paramGlobalSearchResultsMap[param.name] = result;
      // 使用结果的实际key作为列名，确保与row数据的key一致
      if (result.length > 0) {
        paramGlobalSearchColumnsMap[param.name] = Object.keys(result[0]);
      } else {
        paramGlobalSearchColumnsMap[param.name] = displayFields.length > 0 ? displayFields : [];
      }
    } else {
      ElMessage.error('查询失败');
    }
  } catch (e) {
    console.error('参数全局搜索失败:', e);
    ElMessage.error('查询失败');
  } finally {
    paramGlobalSearchLoadingMap[param.name] = false;
  }
};

// 处理参数全局搜索结果行选择
const handleParamGlobalRowSelect = (row: any, param: any) => {
  if (!row || !param) return;
  
  const columns = paramGlobalSearchColumnsMap[param.name] || [];
  
  // 第一列的值保存为value（用于SQL生成）
  const firstField = columns[0];
  // 第二列的值用于显示
  const secondField = columns[1];
  
  if (firstField && row[firstField] !== undefined && row[firstField] !== null) {
    paramValues[param.name] = String(row[firstField]);
    // 第二列的值用于显示，如果存在则用第二列，否则用第一列
    paramSelectLabelMap[param.name] = secondField && row[secondField] !== undefined ? String(row[secondField]) : String(row[firstField]);
  }
  
  paramGlobalPopoverVisible[param.name] = false;
  paramGlobalSearchKeywordMap[param.name] = '';
};

// 全局搜索popover状态（按字段独立管理）
const globalSearchKeywordMap = reactive<Record<string, string>>({});
const globalSearchResultsMap = reactive<Record<string, any[]>>({});
const globalSearchColumnsMap = reactive<Record<string, string[]>>({});
const globalSearchLoadingMap = reactive<Record<string, boolean>>({});
const globalPopoverVisible = reactive<Record<string, boolean>>({});
const searchTriggerRefs = reactive<Record<string, any>>({});

// 计算popover位置（teleport到body后需要计算fixed位置，处理屏幕边缘溢出）
const getPopoverStyle = (field: any) => {
  const triggerEl = searchTriggerRefs[field.fieldName];
  // 根据列数动态计算宽度：每列至少100px，最少400px，最大1200px
  const columns = globalSearchColumnsMap[field.fieldName] || [];
  const columnCount = columns.length;
  const minWidth = 400;
  const maxWidth = 1200;
  const perColumnWidth = 120;
  const popoverWidth = Math.min(maxWidth, Math.max(minWidth, columnCount * perColumnWidth));
  
  if (!triggerEl) {
    return `position: fixed; top: -9999px; left: -9999px; z-index: 99999; width: ${popoverWidth}px; background: #fff; border: 1px solid #e4e7ed; border-radius: 4px; box-shadow: 0 2px 12px 0 rgba(0,0,0,.15);`;
  }
  const rect = triggerEl.getBoundingClientRect();
  const viewportWidth = window.innerWidth;
  // 计算面板右侧位置
  const rightEdge = rect.left + popoverWidth;
  // 如果右侧超出屏幕，则向左偏移
  let left = rect.left;
  if (rightEdge > viewportWidth - 10) {
    left = Math.max(10, viewportWidth - popoverWidth - 10);
  }
  return `position: fixed; top: ${rect.bottom + 4}px; left: ${left}px; z-index: 99999; width: ${popoverWidth}px; background: #fff; border: 1px solid #e4e7ed; border-radius: 4px; box-shadow: 0 2px 12px 0 rgba(0,0,0,.15);`;
};

// 显示全局搜索popover
const showGlobalPopover = (field: any) => {
  globalPopoverVisible[field.fieldName] = true;
  globalSearchKeywordMap[field.fieldName] = globalSearchKeywordMap[field.fieldName] || '';
  // 聚焦内部输入框（使用原生input）
  setTimeout(() => {
    const el = document.querySelector('.panel-' + field.fieldName.replace(/[.\s]/g, '\\.') + ' input');
    if (el && el instanceof HTMLInputElement) {
      el.focus();
    }
  }, 150);
};

// 关闭全局搜索popover
const closeGlobalPopover = (field: any) => {
  globalPopoverVisible[field.fieldName] = false;
  fieldQueryValues[field.fieldName] = '';
  fieldSelectLabelMap[field.fieldName] = '';
  globalSearchKeywordMap[field.fieldName] = '';
};

// 解析SQL SELECT子句，返回{ whereField: 原始字段引用(用于WHERE条件), displayField: 显示字段名(用于表格列) }
const extractSqlFields = (fieldsStr: string): { whereFields: string[], displayFields: string[] } => {
  const whereFields: string[] = [];
  const displayFields: string[] = [];
  const sqlKeywords = ['select', 'from', 'where', 'group', 'order', 'having', 'join', 'on', 'inner', 'left', 'right', 'outer', 'cross', 'union', 'and', 'or', 'not', 'null', 'is', 'in', 'like', 'between', 'case', 'when', 'then', 'else', 'end', 'as', 'desc', 'asc'];
  
  // 按逗号分割，但要注意不在括号内分割
  const parts: string[] = [];
  let depth = 0;
  let current = '';
  for (let i = 0; i < fieldsStr.length; i++) {
    const ch = fieldsStr[i];
    if (ch === '(') depth++;
    else if (ch === ')') depth--;
    else if (ch === ',' && depth === 0) {
      parts.push(current.trim());
      current = '';
      continue;
    }
    current += ch;
  }
  if (current.trim()) parts.push(current.trim());

  parts.forEach((trimmed: string) => {
    // 将多行空格统一为单空格，方便正则匹配
    const normalized = trimmed.replace(/\s+/g, ' ').trim();
    
    // 1. 匹配显式别名: Table.Field AS alias
    const asMatch = normalized.match(/^([\w]+\s*\.\s*[\w]+)\s+as\s+(.+)$/i);
    if (asMatch) {
      whereFields.push(asMatch[1].replace(/\s+/g, ''));  // 使用原始字段引用 WHERE
      displayFields.push(asMatch[2].trim());              // 使用别名显示
      return;
    }
    
    // 2. 匹配隐式别名（带表前缀）: Table.Field Alias（支持中文别名）
    const implicitAliasWithTable = normalized.match(/^([\w]+\s*\.\s*[\w]+)\s+(.+)$/);
    if (implicitAliasWithTable) {
      const potentialAlias = implicitAliasWithTable[2].trim();
      // 检查别名不是SQL关键字
      if (!sqlKeywords.includes(potentialAlias.toLowerCase())) {
        whereFields.push(implicitAliasWithTable[1].replace(/\s+/g, ''));  // 使用原始字段引用 WHERE
        displayFields.push(potentialAlias);                                // 使用别名显示
        return;
      }
    }
    
    // 3. 无别名：直接使用字段名
    const lastPart = trimmed.split('.').pop() || '';
    const cleanName = lastPart.replace(/\s+.*$/, '');
    if (cleanName) {
      whereFields.push(cleanName);
      displayFields.push(cleanName);
    }
  });
  return { whereFields, displayFields };
};

// 执行指定字段的全局搜索
const executeGlobalSearchByField = async (field: any) => {
  const keyword = (globalSearchKeywordMap[field.fieldName] || '').trim();
  if (!keyword) {
    ElMessage.warning('请输入搜索关键词');
    return;
  }

  if (!dataSourceId.value) return;

  globalSearchLoadingMap[field.fieldName] = true;
  try {
    let searchSql: string;
    let whereFields: string[] = [];
    let displayFields: string[] = [];

    // 优先使用字段配置的选项SQL
    if (field.optionsSql && field.optionsSql.trim()) {
      const optionsSql = field.optionsSql.trim();
      
      // 解析选项SQL提取字段名
      const selectMatch = optionsSql.match(/SELECT\s+([\s\S]*?)\s+FROM/i);
      if (!selectMatch) {
        ElMessage.error('无法解析选项SQL语句');
        return;
      }

      const fields = extractSqlFields(selectMatch[1]);
      whereFields = fields.whereFields;
      displayFields = fields.displayFields;

      // 基于选项SQL添加LIKE条件
      let baseSql = optionsSql.replace(/ORDER\s+BY[\s\S]*$/i, '').replace(/;$/, '').trim();
      const likeConditions = whereFields.map((fn: string) => `${fn} LIKE '%${keyword}%'`).join(' OR ');
      
      if (/\bWHERE\b/i.test(baseSql)) {
        searchSql = baseSql.replace(/\bWHERE\b/i, `WHERE (${likeConditions}) AND`);
      } else {
        const fromMatch = baseSql.match(/(.*?\bFROM\b\s+[\s\S]*?)(\bWHERE\b|\bORDER\b|\bGROUP\b|\bHAVING\b|\bLIMIT\b|\bUNION\b|$)/i);
        if (fromMatch) {
          searchSql = fromMatch[1] + ' WHERE (' + likeConditions + ')' + (fromMatch[2] || '');
        } else {
          searchSql = baseSql + ' WHERE (' + likeConditions + ')';
        }
      }
    } else {
      // 没有选项SQL时，使用报表SQL
      if (!currentSql.value) {
        ElMessage.error('没有可用的SQL语句');
        return;
      }

      const selectMatch = currentSql.value.match(/SELECT\s+([\s\S]*?)\s+FROM/i);
      if (!selectMatch) {
        ElMessage.error('无法解析报表SQL语句');
        return;
      }

      const fields = extractSqlFields(selectMatch[1]);
      whereFields = fields.whereFields;
      displayFields = fields.displayFields;

      let baseSql = currentSql.value.replace(/ORDER\s+BY[\s\S]*$/i, '').replace(/;$/, '').trim();
      const likeConditions = whereFields.map((fn: string) => `${fn} LIKE '%${keyword}%'`).join(' OR ');
      
      if (/\bWHERE\b/i.test(baseSql)) {
        searchSql = baseSql.replace(/\bWHERE\b/i, `WHERE (${likeConditions}) AND`);
      } else {
        const fromMatch = baseSql.match(/(.*?\bFROM\b\s+\S+)(.*)/i);
        if (fromMatch) {
          searchSql = fromMatch[1] + ' WHERE ' + likeConditions + (fromMatch[2] || '');
        } else {
          searchSql = baseSql + ' WHERE ' + likeConditions;
        }
      }
    }

    if (whereFields.length === 0) {
      ElMessage.error('无法提取字段名');
      return;
    }

    // Oracle返回的字段：有别名用别名，无别名转小写
    const displayFieldNames = displayFields.map((fn: string) => fn.toLowerCase());
    
    // 缓存显示字段名用于表格列显示
    globalSearchColumnsMap[field.fieldName] = displayFieldNames;

    // 直接在原SQL末尾添加ROWNUM限制，不嵌套SELECT
    searchSql = searchSql + (searchSql.trim().endsWith(';') ? '' : ' ') + 'AND ROWNUM <= 100';
    // 清理末尾多余的空格和分号
    searchSql = searchSql.replace(/\s+AND ROWNUM/, ' AND ROWNUM').replace(/;;$/, ';');

    const queryRes = await service.post('/api/sysDataSource/executeSql', {
      sql: searchSql,
      dataSourceId: dataSourceId.value
    });

    if (queryRes.data.code === 200 && queryRes.data.result) {
      const result = queryRes.data.result || [];
      globalSearchResultsMap[field.fieldName] = result;
      
      if (result.length === 0) {
        ElMessage.info('未找到匹配的数据');
      }
    }
  } catch (e) {
    console.error('全局搜索失败:', e);
    ElMessage.error('搜索失败：' + (e as Error).message);
  } finally {
    globalSearchLoadingMap[field.fieldName] = false;
  }
};

// 点击表格行，填充第一个字段值到输入框并关闭popover
const handleGlobalRowSelect = (row: any, field: any) => {
  if (!row || !field) return;
  
  const columns = globalSearchColumnsMap[field.fieldName] || [];
  
  // 第一列的值保存为value（用于SQL生成）
  const firstField = columns[0];
  // 第二列的值用于显示
  const secondField = columns[1];
  
  if (firstField && row[firstField] !== undefined) {
    fieldQueryValues[field.fieldName] = String(row[firstField]);
    // 第二列的值用于显示，如果存在则用第二列，否则用第一列
    fieldSelectLabelMap[field.fieldName] = secondField && row[secondField] !== undefined ? String(row[secondField]) : String(row[firstField]);
  }
  
  globalPopoverVisible[field.fieldName] = false;
};

// 获取字典选项（响应式）
const getDictOptions = (dictConfigId: number) => {
  const id = Number(dictConfigId);
  if (!id) return [];
  // 访问 dictOptionCache 以建立响应式依赖
  void dictOptionCache[id];
  const options = dictOptionCache[id] || [];
  return options;
};

// 获取SQL选项（响应式）
const getSqlOptions = (optionsSql: string) => {
  if (!optionsSql || !optionsSql.trim()) return [];
  const key = optionsSql.trim();
  // 访问 sqlOptionCache 以建立响应式依赖
  void sqlOptionCache[key];
  const options = sqlOptionCache[key] || [];
  return options;
};

// 加载SQL选项
const loadSqlOptions = async (optionsSql: string) => {
  const key = optionsSql?.trim();
  if (!key || sqlOptionCache[key] || !dataSourceId.value) return;
  
  try {
    const queryRes = await service.post('/api/sysDataSource/executeSql', { 
      sql: key, 
      dataSourceId: dataSourceId.value 
    });
    
    if (queryRes.data.code === 200 && queryRes.data.result) {
      const result = queryRes.data.result || [];
      
      // 解析结果，取第一个字段为value，第二个为label
      sqlOptionCache[key] = result.map((item: any) => {
        const keys = Object.keys(item);
        const value = keys.length > 0 ? item[keys[0]] : '';
        const label = keys.length > 1 ? item[keys[1]] : value;
        return { value, label };
      }).filter((opt: any) => opt.value !== undefined && opt.value !== null);
    } else {
      console.error('SQL查询接口返回错误码:', queryRes.data.code, queryRes.data.message);
    }
  } catch (e) {
    console.error('加载SQL选项失败:', e);
  }
};

const dateShortcuts = [
  {
    text: '本周',
    value: () => {
      const start = dayjs().startOf('week').add(1, 'day').toDate();
      const end = dayjs().endOf('week').add(1, 'day').toDate();
      return [start, end];
    },
  },
  {
    text: '上周',
    value: () => {
      const start = dayjs().subtract(1, 'week').startOf('week').add(1, 'day').toDate();
      const end = dayjs().subtract(1, 'week').endOf('week').add(1, 'day').toDate();
      return [start, end];
    },
  },
  {
    text: '本月',
    value: () => {
      const start = dayjs().startOf('month').toDate();
      const end = dayjs().endOf('month').toDate();
      return [start, end];
    },
  },
  {
    text: '上月',
    value: () => {
      const start = dayjs().subtract(1, 'month').startOf('month').toDate();
      const end = dayjs().subtract(1, 'month').endOf('month').toDate();
      return [start, end];
    },
  },
  {
    text: '本季',
    value: () => {
      const start = dayjs().startOf('quarter').toDate();
      const end = dayjs().endOf('quarter').toDate();
      return [start, end];
    },
  },
  {
    text: '上季',
    value: () => {
      const start = dayjs().subtract(1, 'quarter').startOf('quarter').toDate();
      const end = dayjs().subtract(1, 'quarter').endOf('quarter').toDate();
      return [start, end];
    },
  },
  {
    text: '本年',
    value: () => {
      const start = dayjs().startOf('year').toDate();
      const end = dayjs().endOf('year').toDate();
      return [start, end];
    },
  },
  {
    text: '上年',
    value: () => {
      const start = dayjs().subtract(1, 'year').startOf('year').toDate();
      const end = dayjs().subtract(1, 'year').endOf('year').toDate();
      return [start, end];
    },
  },
];

const tableData = computed(() => {
  let data = [...reportData.value];
  
  // 找到当前有效的排序列（优先用户设置的，否则默认配置的）
  let activeSortField = null;
  let activeOrder = '';
  
  // 先看是否有用户设置的排序
  for (const field of displayFields.value) {
    const columnName = field.fieldText || field.fieldName;
    if (columnSortState[columnName] && columnSortState[columnName] !== '') {
      activeSortField = field;
      activeOrder = columnSortState[columnName];
      break;
    }
  }
  
  // 如果用户没设置，看是否有默认配置的排序
  if (!activeSortField) {
    activeSortField = displayFields.value.find((f: any) => f.orderType && (f.orderType === 'asc' || f.orderType === 'desc'));
    if (activeSortField) {
      activeOrder = activeSortField.orderType === 'asc' ? 'ascending' : 'descending';
    }
  }
  
  // 执行排序
  if (activeSortField && activeOrder) {
    data.sort((a, b) => {
      let valA = getCellValue(a, activeSortField);
      let valB = getCellValue(b, activeSortField);
      
      const numA = Number(valA);
      const numB = Number(valB);
      
      if (!isNaN(numA) && !isNaN(numB)) {
        return activeOrder === 'ascending' ? numB - numA : numA - numB;
      }
      
      valA = String(valA);
      valB = String(valB);
      if (activeOrder === 'ascending') {
        return valB.localeCompare(valA, 'zh-CN');
      } else {
        return valA.localeCompare(valB, 'zh-CN');
      }
    });
  }
  
  const start = (queryParams.page - 1) * queryParams.pageSize;
  const end = start + queryParams.pageSize;
  return data.slice(start, end);
});

const hasTotalFields = computed(() => {
  return displayFields.value.some((field: any) => field.total);
});

// 默认排序配置（给Element Plus用）
const defaultSort = computed(() => {
  const firstSortField = displayFields.value.find((f: any) => f.orderType && (f.orderType === 'asc' || f.orderType === 'desc'));
  if (firstSortField) {
    return {
      prop: firstSortField.fieldText || firstSortField.fieldName,
      order: firstSortField.orderType === 'asc' ? 'ascending' : 'descending'
    };
  }
  return {};
});

// 判断是否应该在表头显示排序标签
const shouldShowSortLabel = (field: any) => {
  // 只有配置了orderType的列才显示
  return field.orderType && (field.orderType === 'asc' || field.orderType === 'desc');
};

// 获取排序标签文本
const getSortLabel = (field: any) => {
  if (field.orderType === 'asc') {
    return '升序';
  } else if (field.orderType === 'desc') {
    return '降序';
  }
  return '';
};

const parseFieldOptions = (optionsStr: string) => {
  if (!optionsStr) return [];
  return optionsStr.split(';').filter(Boolean).map((item: string) => {
    const parts = item.split(':');
    return { value: parts[0]?.trim(), label: parts[1]?.trim() || parts[0]?.trim() };
  });
};

const loadDictOptions = async (dictConfigId: number) => {
  const id = Number(dictConfigId);
  if (!id || dictOptionCache[id]) return;
  try {
    const res = await getAPI(SysDictDataApi).apiSysDictDataListGet(id);
    if (res.data.code === 200) {
      const result = res.data.result || [];
      dictOptionCache[id] = result.filter((item: any) => item.status === 1).map((item: any) => ({
        value: item.value,
        label: item.label
      }));
    } else {
      console.error('字典接口返回错误码:', res.data.code, res.data.message);
    }
  } catch (e) {
    console.error('加载字典选项失败:', e);
  }
};

// 日期范围默认值映射（月数）
const getDateRangeMonths = (range: string): number => {
  switch (range) {
    case '1个月内': return 1;
    case '3个月内': return 3;
    case '6个月内': return 6;
    case '1年内': return 12;
    case '指定天数': return 0; // 特殊处理
    default: return 1;
  }
};

// 获取日期范围最大天数
const getMaxDays = (item: any): number => {
  if (item.defaultRange === '指定天数') {
    return item.customDays || 30;
  }
  const months = getDateRangeMonths(item.defaultRange);
  return months * 30;
};

// 日期范围变更时验证
const onDateRangeChange = (val: any[], item: any, source: 'field' | 'param') => {
  if (!val || val.length !== 2 || !val[0] || !val[1]) return;
  
  const defaultRange = item.defaultRange;
  if (!defaultRange) return;
  
  const start = new Date(val[0]);
  const end = new Date(val[1]);
  const daysDiff = Math.floor((end.getTime() - start.getTime()) / (1000 * 60 * 60 * 24));
  const maxDays = getMaxDays(item);
  
  if (daysDiff > maxDays) {
    const label = source === 'field' ? (item.fieldText || item.fieldName) : (item.displayName || item.name);
    ElMessage.warning(`${label}：日期范围超过${defaultRange}限制（当前${daysDiff}天，最大允许${maxDays}天）`);
    
    // 恢复为默认范围
    const today = new Date();
    const startDate = new Date(today);
    startDate.setDate(startDate.getDate() - maxDays);
    const fmt = (d: Date) => d.toISOString().split('T')[0];
    
    if (source === 'field') {
      fieldQueryValues[item.fieldName] = [fmt(startDate), fmt(today)];
    } else {
      paramValues[item.name] = [fmt(startDate), fmt(today)];
    }
  }
};

// 应用默认范围：报表加载时自动按默认范围赋值查询条件
const applyDefaultRanges = (items: any[], queryValues: Record<string, any>, source: 'field' | 'param') => {
  items.forEach((item: any) => {
    const controlType = source === 'field' ? item.type : item.controlType;
    const name = source === 'field' ? item.fieldName : item.name;
    const defaultRange = item.defaultRange;

    if (!defaultRange && defaultRange !== 0) {
      return;
    }

    // 字段配置(source='field')：只对日期范围类型应用默认值
    if (source === 'field' && controlType === 'dateRange') {
      const today = new Date();
      const startDate = new Date(today);
      
      if (defaultRange === '指定天数') {
        const days = item.customDays || 30;
        startDate.setDate(startDate.getDate() - days);
      } else {
        const months = getDateRangeMonths(defaultRange);
        startDate.setMonth(startDate.getMonth() - months);
      }
      const fmt = (d: Date) => d.toISOString().split('T')[0];
      queryValues[name] = [fmt(startDate), fmt(today)];
      return;
    }

    // 参数配置(source='param')：所有类型都应用默认值
    if (source === 'param') {
      if (controlType === 'input') {
        queryValues[name] = defaultRange;
      } else if (controlType === 'select') {
        const dictKey = item.dictConfig;
        const optionsSql = item.optionsSql;
        if (optionsSql && sqlOptionCache[optionsSql]) {
          const opts = sqlOptionCache[optionsSql];
          const idx = Number(defaultRange);
          if (opts[idx]) queryValues[name] = opts[idx].value;
        } else if (dictKey && dictOptionCache[dictKey]) {
          const opts = dictOptionCache[dictKey];
          const idx = Number(defaultRange);
          if (opts[idx]) queryValues[name] = opts[idx].value;
        }
      } else if (controlType === 'number') {
        queryValues[name] = Number(defaultRange);
      } else if (controlType === 'date') {
        queryValues[name] = defaultRange;
      } else if (controlType === 'dateRange') {
        const today = new Date();
        const startDate = new Date(today);
        
        if (defaultRange === '指定天数') {
          const days = item.customDays || 30;
          startDate.setDate(startDate.getDate() - days);
        } else {
          const months = getDateRangeMonths(defaultRange);
          startDate.setMonth(startDate.getMonth() - months);
        }
        const fmt = (d: Date) => d.toISOString().split('T')[0];
        queryValues[name] = [fmt(startDate), fmt(today)];
      }
    }
  });
};

const loadReportDetail = async () => {
  if (!reportId.value) {
    ElMessage.error('报表ID不存在');
    goBack();
    return;
  }

  loading.value = true;
  try {
    const res = await getAPI(ReportApi).apiSysReportDetailGet(undefined, { params: { id: reportId.value } });
    if (res.data.code === 200 && res.data.result) {
      const report = res.data.result;
      reportName.value = report.name || '报表预览';
      // 同步更新路由meta.title，使标签页名称与菜单名称一致
      route.meta.title = reportName.value;
      // 同步更新tagsView中的标题（传入参数以匹配正确的标签页）
      tagsViewStore.updateTagsViewTitle(route.path, reportName.value, route.params);
      currentSql.value = report.sql || '';
      dataSourceId.value = report.dataSourceId || 0;

      // 获取数据源类型（用于SQL拼接时区分Oracle和其他数据库）
      if (dataSourceId.value) {
        try {
          console.log('Fetching data source detail for ID:', dataSourceId.value);
          const dsRes = await service.get(`/api/sysDataSource/detail`, { params: { id: dataSourceId.value } });
          console.log('Data source response:', dsRes.data);
          if (dsRes.data.code === 200 && dsRes.data.result) {
            console.log('Data source result:', dsRes.data.result);
            console.log('DbType value:', dsRes.data.result.dbType);
            dataSourceDbType.value = (dsRes.data.result.dbType || '').toLowerCase();
            console.log('dataSourceDbType set to:', dataSourceDbType.value);
          }
        } catch (e) {
          console.error('获取数据源类型失败:', e);
        }
      }

      if (report.fieldConfig) {
        try {
          fieldList.value = JSON.parse(report.fieldConfig);
          fieldList.value.forEach((field: any) => {
            if (field && field.show === undefined) field.show = true;
            if (field && field.query === undefined) field.query = false;
            if (field && field.total === undefined) field.total = false;
            if (field && field.defaultRange === undefined) field.defaultRange = '';
            if (field && field.lockRange === undefined) field.lockRange = false;
          });

          // 检测并处理重复的fieldText，避免后端ExpandoObject键冲突
          const textCount: Record<string, number> = {};
          fieldList.value.forEach((f: any) => {
            const key = f.fieldText || f.fieldName;
            textCount[key] = (textCount[key] || 0) + 1;
          });
          const usedNames: Record<string, number> = {};
          fieldList.value.forEach((f: any) => {
            const key = f.fieldText || f.fieldName;
            if (textCount[key] > 1) {
              usedNames[key] = (usedNames[key] || 0) + 1;
              if (usedNames[key] > 1) {
                f.fieldText = `${key}_${usedNames[key] - 1}`;
              }
            }
          });

          const loadPromises: Promise<void>[] = [];
          queryFields.value.forEach((field: any) => {
            if (field.type === 'select') {
              if (field.dictConfig) {
                loadPromises.push(loadDictOptions(field.dictConfig));
              } else if (field.optionsSql) {
                loadPromises.push(loadSqlOptions(field.optionsSql));
              }
            }
          });

          // 等待所有选项加载完成
          if (loadPromises.length > 0) {
            await Promise.all(loadPromises);
          }
        } catch (e) {
          console.error('解析字段配置失败:', e);
          fieldList.value = [];
        }
      }

      if (report.paramConfig) {
        try {
          paramList.value = JSON.parse(report.paramConfig);
          paramList.value.forEach((param: any) => {
            if (param && param.name) {
              if (param.controlType === 'dateRange') {
                paramValues[param.name] = [];
              } else {
                paramValues[param.name] = '';
              }
              if (param && param.defaultRange === undefined) param.defaultRange = '';
              if (param && param.lockRange === undefined) param.lockRange = false;
            }
          });

          // 加载参数字典选项和SQL选项
          const paramLoadPromises: Promise<void>[] = [];
          queryParamList.value.forEach((param: any) => {
            if (param.controlType === 'select') {
              if (param.dictConfig) {
                paramLoadPromises.push(loadDictOptions(param.dictConfig));
              } else if (param.optionsSql) {
                paramLoadPromises.push(loadSqlOptions(param.optionsSql));
              }
            }
          });
          if (paramLoadPromises.length > 0) {
            await Promise.all(paramLoadPromises);
          }
          // 应用参数默认范围
          applyDefaultRanges(queryParamList.value, paramValues, 'param');
        } catch (e) {
          console.error('解析参数配置失败:', e);
          paramList.value = [];
        }
      }

      queryFields.value.forEach((field: any) => {
        if (field.type === 'dateRange') {
          fieldQueryValues[field.fieldName] = [];
        } else if (field.type === 'number') {
          fieldQueryValues[field.fieldName] = undefined;
          fieldQueryOperators[field.fieldName] = '=';
        } else {
          fieldQueryValues[field.fieldName] = '';
        }
      });

      // 应用默认范围：报表加载时自动按默认范围赋值查询条件
      applyDefaultRanges(queryFields.value, fieldQueryValues, 'field');
    } else {
      ElMessage.error(res.data.message || '获取报表详情失败');
      goBack();
    }
  } catch (error: any) {
    console.error('获取报表详情失败:', error);
    ElMessage.error('获取报表详情失败');
    goBack();
  } finally {
    loading.value = false;
  }
};

const getCellValue = (row: any, field: any) => {
  // 格式化数字的辅助函数
  const formatNumber = (val: any) => {
    // 只有当字段类型是数字且配置了小数位时才格式化
    if (field.type === 'number' && field.decimalPlaces !== undefined && field.decimalPlaces !== null && field.decimalPlaces !== '') {
      const num = Number(val);
      if (!isNaN(num)) {
        return num.toFixed(field.decimalPlaces);
      }
    }
    return val;
  };

  if (row._isSummary) {
    if (field.total) {
      const key = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
      const val = row[key];
      return typeof val === 'number' ? formatNumber(val) : val;
    }
    const key = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
    return row[key] || '';
  }
  
  // 优先级1: 直接使用 fieldText（列别名）
  if (field.fieldText && field.fieldText.trim() !== '' && row[field.fieldText] !== undefined) {
    return formatNumber(row[field.fieldText]);
  }
  
  // 优先级2: 使用 fieldName
  if (row[field.fieldName] !== undefined) {
    return formatNumber(row[field.fieldName]);
  }
  
  // 优先级3: 忽略大小写精确匹配
  for (const rowKey of Object.keys(row)) {
    if (rowKey.toLowerCase() === field.fieldName.toLowerCase()) {
      return formatNumber(row[rowKey]);
    }
  }
  
  // 优先级4: 忽略大小写匹配 fieldText
  if (field.fieldText && field.fieldText.trim() !== '') {
    for (const rowKey of Object.keys(row)) {
      if (rowKey.toLowerCase() === field.fieldText.toLowerCase()) {
        return formatNumber(row[rowKey]);
      }
    }
  }
  
  // 优先级5: 包含匹配（字段名包含在rowKey中或rowKey包含在字段名中）
  for (const rowKey of Object.keys(row)) {
    const rowKeyLower = rowKey.toLowerCase();
    const fieldNameLower = field.fieldName.toLowerCase();
    const fieldTextLower = field.fieldText ? field.fieldText.toLowerCase() : '';
    
    if (rowKeyLower.includes(fieldNameLower) || fieldNameLower.includes(rowKeyLower)) {
      return formatNumber(row[rowKey]);
    }
    
    if (fieldTextLower && (rowKeyLower.includes(fieldTextLower) || fieldTextLower.includes(rowKeyLower))) {
      return formatNumber(row[rowKey]);
    }
  }
  
  return '';
};

const getSummaries = (param: any) => {
  const { columns } = param;
  const sums: string[] = [];
  columns.forEach((column: any, index: number) => {
    if (index === 0) {
      sums[index] = '合计';
      return;
    }
    const field = displayFields.value.find((f: any) => (f.fieldText || f.fieldName) === column.label);
    if (field && field.total) {
      const values = allReportData.value.map((item: any) => {
        // 优先使用 fieldText（列别名）作为键名，因为子查询结果使用别名
        const key = (field.fieldText && field.fieldText.trim() !== '') ? field.fieldText : field.fieldName;
        const val = item[key];
        const num = Number(val);
        return isNaN(num) ? 0 : num;
      });
      const sum = values.reduce((prev: number, curr: number) => prev + curr, 0);
      sums[index] = sum.toFixed(2);
    } else {
      sums[index] = '';
    }
  });
  return sums;
};

// 替换SQL中的@参数占位符
const replaceSqlParams = (baseSql: string): string => {
  let sql = baseSql;
  const processedParams: Record<string, any> = {};
  const paramConfig = paramList.value || [];

  // 提取SQL中所有@参数
  const sqlParams: string[] = [];
  const paramRegex = /@[\w\u4e00-\u9fa5]+/g;
  let match;
  while ((match = paramRegex.exec(sql)) !== null) {
    const param = match[0];
    if (!sqlParams.includes(param)) sqlParams.push(param);
  }

  // 处理参数值
  paramConfig.forEach((param: any) => {
    if (!param || !param.name) return;
    const value = paramValues[param.name];

    if (param.controlType === 'dateRange') {
      const formatDate = (d: any) => {
        if (!d) return null;
        try {
          const date = new Date(d);
          if (isNaN(date.getTime())) return null;
          return date.getFullYear() + '-' + String(date.getMonth() + 1).padStart(2, '0') + '-' + String(date.getDate()).padStart(2, '0');
        } catch (e) {
          return null;
        }
      };
      let startDate: string | null = null;
      let endDate: string | null = null;
      if (Array.isArray(value) && value.length === 2 && value[0] && value[1]) {
        startDate = formatDate(value[0]);
        endDate = formatDate(value[1]);
      } else {
        startDate = '0001-01-01';
        endDate = '9999-12-31';
      }

      if (startDate && endDate) {
        processedParams[param.name] = startDate;
        if (param.endParam) {
          processedParams[param.endParam] = endDate;
        } else {
          // 自动匹配结束参数
          const paramName = param.name;
          for (const sqlParam of sqlParams) {
            const cleanSqlParam = sqlParam.replace(/^@/, '');
            if (cleanSqlParam !== paramName && !processedParams[cleanSqlParam] && !processedParams[sqlParam] && !processedParams[sqlParam.replace(/^@/, '')]) {
              const isDateRelated = (p: string) => p.includes('rq') || p.includes('date') || p.includes('time');
              if (isDateRelated(paramName) && isDateRelated(cleanSqlParam)) {
                processedParams[cleanSqlParam] = endDate;
                break;
              }
            }
          }
        }
      }
    } else if (param.controlType === 'date') {
      if (value) {
        try {
          const date = new Date(value);
          if (!isNaN(date.getTime())) {
            processedParams[param.name] = date.getFullYear() + '-' + String(date.getMonth() + 1).padStart(2, '0') + '-' + String(date.getDate()).padStart(2, '0');
          }
        } catch (e) {
          // ignore
        }
      }
    } else if (value !== undefined && value !== null && value !== '') {
      processedParams[param.name] = value;
    }
  });

  // 替换SQL中的参数占位符
  for (const [key, val] of Object.entries(processedParams)) {
    const cleanKey = key.replace(/^@/, '');
    const isDateType = typeof val === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(val);
    if (isDateType) {
      sql = sql.replace(new RegExp('@' + cleanKey, 'g'), String(val));
    } else {
      sql = sql.replace(new RegExp('@' + cleanKey, 'g'), "'" + val + "'");
    }
  }

  return sql;
};

// 修复SQL中重复的列别名（直接修改SQL字符串）
// 策略：解析SELECT字段列表，对重复的别名添加 _1, _2 后缀
const fixDuplicateSqlAliases = (sql: string, fields: any[]): string => {
  // 找到SELECT和FROM之间的部分（注意处理嵌套SELECT）
  const selectIdx = sql.search(/\bSELECT\b/i);
  if (selectIdx === -1) return sql;

  // 从SELECT后面开始，找到最外层的FROM（不在子查询括号内）
  const selectPart = sql.substring(selectIdx);
  let depth = 0;
  let fromIdx = -1;
  let inSq = false;
  let inDq = false;
  for (let i = 7; i < selectPart.length; i++) { // 跳过 "SELECT "
    const ch = selectPart[i];
    if (ch === "'" && !inDq) { inSq = !inSq; continue; }
    if (ch === '"' && !inSq) { inDq = !inDq; continue; }
    if (!inSq && !inDq) {
      if (ch === '(') depth++;
      else if (ch === ')') depth--;
      else if (depth === 0 && selectPart.substring(i, i + 5).toUpperCase() === 'FROM ') {
        fromIdx = i;
        break;
      }
    }
  }
  if (fromIdx === -1) return sql;

  const prefix = sql.substring(0, selectIdx);
  const selectKw = selectPart.substring(0, 7);
  const selectFieldsStr = selectPart.substring(7, fromIdx);
  const suffix = sql.substring(selectIdx + fromIdx);

  // 按逗号分割字段列表（处理括号嵌套、引号、CASE WHEN...END）
  const fieldParts: string[] = [];
  let current = '';
  let parenDepth = 0;
  let caseDepth = 0;
  inSq = false;
  inDq = false;
  for (let i = 0; i < selectFieldsStr.length; i++) {
    const ch = selectFieldsStr[i];
    if (ch === "'" && !inDq) { inSq = !inSq; current += ch; continue; }
    if (ch === '"' && !inSq) { inDq = !inDq; current += ch; continue; }
    if (!inSq && !inDq) {
      // CASE 关键字
      if (selectFieldsStr.substring(i, i + 4).toUpperCase() === 'CASE' && (i + 4 >= selectFieldsStr.length || /\s/.test(selectFieldsStr[i + 4]))) {
        caseDepth++;
      }
      // END 关键字（后跟空格、逗号或换行）
      if (selectFieldsStr.substring(i, i + 3).toUpperCase() === 'END' && (i + 3 >= selectFieldsStr.length || /[\s,)\n\r]/.test(selectFieldsStr[i + 3]))) {
        if (caseDepth > 0) caseDepth--;
      }
      if (ch === '(') { parenDepth++; current += ch; continue; }
      if (ch === ')') { parenDepth--; current += ch; continue; }
      if (ch === ',' && parenDepth === 0 && caseDepth === 0) {
        fieldParts.push(current.trim());
        current = '';
        continue;
      }
    }
    current += ch;
  }
  if (current.trim()) fieldParts.push(current.trim());

  // 从每个字段提取别名
  const aliasCount: Record<string, number> = {};
  const fieldAliases: string[] = [];
  fieldParts.forEach((part) => {
    const m = part.match(/\s+(?:as\s+)?([^\s,()]+)$/i);
    if (m) {
      const alias = m[1].replace(/[,;]+$/, '');
      fieldAliases.push(alias);
      aliasCount[alias] = (aliasCount[alias] || 0) + 1;
    } else {
      fieldAliases.push('');
    }
  });

  const hasDuplicates = Object.values(aliasCount).some(c => c > 1);
  if (!hasDuplicates) return sql;

  // 对重复别名添加后缀
  const aliasSeen: Record<string, number> = {};
  const rewrittenParts = fieldParts.map((part, idx) => {
    const alias = fieldAliases[idx];
    if (!alias || aliasCount[alias] <= 1) return part;

    aliasSeen[alias] = (aliasSeen[alias] || 0) + 1;
    const occ = aliasSeen[alias];
    if (occ <= 1) return part;

    const newAlias = `${alias}_${occ - 1}`;
    // 替换末尾的别名
    const m = part.match(/^(.*?)(\s+(?:as\s+)?)\s*([^\s,()]+)$/i);
    if (m) return `${m[1]}${m[2]} ${newAlias}`;
    return part;
  });

  return prefix + selectKw + rewrittenParts.join(', ') + ' ' + suffix;
};

// 检测内层SQL中某字段是否为To_Char格式（返回字符串）
const isFieldToCharFormat = (sql: string, fieldName: string): boolean => {
  if (dataSourceDbType.value !== 'oracle') return false;
  
  // 匹配 To_Char(... , '...') 别名 或 To_Char(...) as 别名
  // 支持多行、大小写、空格
  const patterns = [
    new RegExp(`to_char\\s*\\([^)]+\\)\\s+(?:as\\s+)?${escapeRegex(fieldName)}`, 'i'),
    new RegExp(`to_char\\s*\\([^)]+\\)\\s+(?:as\\s+)?\"${escapeRegex(fieldName)}\"`, 'i'),
    new RegExp(`to_char\\s*\\([^)]+\\)\\s+(?:as\\s+)?'${escapeRegex(fieldName)}'`, 'i'),
  ];
  
  return patterns.some(pattern => pattern.test(sql));
};

// 转义正则特殊字符
const escapeRegex = (str: string): string => {
  return str.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
};

// 将参数替换后的SQL作为子查询，在外层追加字段查询条件
const wrapSqlWithFieldQuery = (paramReplacedSql: string): string => {
  const conditions: string[] = [];

  // 第一步：修复SQL中重复的列别名
  let fixedSql = fixDuplicateSqlAliases(paramReplacedSql, fieldList.value);

  queryFields.value.forEach((field: any) => {
    const value = fieldQueryValues[field.fieldName];
    if (value === undefined || value === null || value === '') return;

    const colName = field.fieldText && field.fieldText.trim() !== '' ? field.fieldText : field.fieldName;
    const quotedColName = /[\u4e00-\u9fa5]/.test(colName) || colName.includes('.') ? `"${colName}"` : colName;

    if (field.type === 'dateRange') {
      if (Array.isArray(value) && value.length === 2 && value[0] && value[1]) {
        // Oracle: 检测内层SQL该字段是否为To_Char格式
        if (dataSourceDbType.value === 'oracle') {
          if (isFieldToCharFormat(fixedSql, colName)) {
            // 内层已用To_Char转为字符串，外层用字符串比较
            conditions.push(`b.${quotedColName} >= '${value[0]}' AND b.${quotedColName} <= '${value[1]}'`);
          } else {
            // 内层是原始DATE类型，外层用TO_DATE比较
            conditions.push(`b.${quotedColName} >= TO_DATE('${value[0]} 00:00:00', 'YYYY-MM-DD HH24:MI:SS') AND b.${quotedColName} <= TO_DATE('${value[1]} 23:59:59', 'YYYY-MM-DD HH24:MI:SS')`);
          }
        } else {
          conditions.push(`b.${quotedColName} >= '${value[0]}' AND b.${quotedColName} <= '${value[1]}'`);
        }
      }
    } else if (field.type === 'date') {
      if (dataSourceDbType.value === 'oracle') {
        if (isFieldToCharFormat(fixedSql, colName)) {
          conditions.push(`b.${quotedColName} = '${value}'`);
        } else {
          conditions.push(`b.${quotedColName} = TO_DATE('${value} 00:00:00', 'YYYY-MM-DD HH24:MI:SS')`);
        }
      } else {
        conditions.push(`b.${quotedColName} = '${value}'`);
      }
    } else if (field.type === 'select') {
      conditions.push(`b.${quotedColName} = '${value}'`);
    } else if (field.type === 'number') {
      if (isNaN(Number(value))) return;
      const operator = fieldQueryOperators[field.fieldName] || '=';
      conditions.push(`b.${quotedColName} ${operator} ${value}`);
    } else {
      conditions.push(`b.${quotedColName} like '%${value}%'`);
    }
  });

  if (conditions.length === 0) {
    return fixedSql;
  }

  const whereClause = conditions.join(' AND ');
  const cleanSql = fixedSql.replace(/;\s*$/, '').trim();
  return `SELECT * FROM (${cleanSql}) b WHERE ${whereClause}`;
};

const handleQuery = async () => {
  if (!currentSql.value) {
    ElMessage.warning('报表SQL为空');
    return;
  }

  loading.value = true;
  try {
    if (!dataSourceId.value) {
      ElMessage.error('报表数据源未配置');
      return;
    }

    // 第一步：替换SQL中的@参数占位符
    let sql = replaceSqlParams(currentSql.value);
    // 第二步：将SQL作为子查询，在外层追加字段查询条件（同时处理重复列别名）
    sql = wrapSqlWithFieldQuery(sql);
    console.log('最终SQL:', sql);

    const queryRes = await service.post('/api/sysDataSource/executeSql', { sql, dataSourceId: dataSourceId.value });

    if (queryRes.data.code === 200 && queryRes.data.result) {
      allReportData.value = queryRes.data.result;
      reportData.value = [...allReportData.value];
      total.value = reportData.value.length;
      
      // 只有第一次加载时，才初始化排序状态
      if (isFirstLoad.value) {
        isFirstLoad.value = false;
        // 找到第一个有排序配置的列
        const firstSortField = displayFields.value.find((f: any) => f.orderType && (f.orderType === 'asc' || f.orderType === 'desc'));
        if (firstSortField) {
          // 设置第一个排序列的状态，让用户点击时直接切换
          const columnName = firstSortField.fieldText || firstSortField.fieldName;
          columnSortState[columnName] = firstSortField.orderType === 'asc' ? 'ascending' : 'descending';
        }
      }
    } else {
      ElMessage.error(queryRes.data.message || '执行SQL失败');
      reportData.value = [];
      allReportData.value = [];
      total.value = 0;
    }
  } catch (error: any) {
    console.error('执行报表查询失败:', error);
    ElMessage.error('执行报表查询失败: ' + (error.message || ''));
    reportData.value = [];
    allReportData.value = [];
    total.value = 0;
  } finally {
    loading.value = false;
  }
};

const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  queryParams.page = 1;
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
};

const handleSortChange = ({ prop, order }: any) => {
  // 更新对应列的排序状态
  columnSortState[prop] = order || '';
  // 排序时重置到第一页
  queryParams.page = 1;
};

const resetFieldParams = () => {
  queryFields.value.forEach((field: any) => {
    if (field.type === 'dateRange') {
      fieldQueryValues[field.fieldName] = [];
    } else if (field.type === 'number') {
      fieldQueryValues[field.fieldName] = undefined;
      fieldQueryOperators[field.fieldName] = '=';
    } else {
      fieldQueryValues[field.fieldName] = '';
    }
  });
  applyDefaultRanges(queryFields.value, fieldQueryValues, 'field');
};

const resetParams = () => {
  (paramList.value || []).forEach((param: any) => {
    if (!param || !param.name) return;
    if (param.controlType === 'dateRange') {
      paramValues[param.name] = [];
    } else {
      paramValues[param.name] = '';
    }
  });
  applyDefaultRanges(queryParamList.value, paramValues, 'param');
};

const resetAllParams = () => {
  resetParams();
  resetFieldParams();
};

const getCurrentPageData = () => {
  const start = (queryParams.page - 1) * queryParams.pageSize;
  const end = start + queryParams.pageSize;
  return reportData.value.slice(start, end);
};

// 格式化日期为年月日时分秒
const formatDateTime = (date: Date) => {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  const hours = String(date.getHours()).padStart(2, '0');
  const minutes = String(date.getMinutes()).padStart(2, '0');
  const seconds = String(date.getSeconds()).padStart(2, '0');
  return `${year}${month}${day}${hours}${minutes}${seconds}`;
};

// 应用样式到工作表
const applyStyles = (ws: any, headerCount: number) => {
  const range = XLSX.utils.decode_range(ws['!ref']);
  
  // 边框样式（按照项目已有工具的格式）
  const borderStyle = {
    top: {
      style: 'thin',
      color: {
        rgb: '000000',
      },
    },
    bottom: {
      style: 'thin',
      color: {
        rgb: '000000',
      },
    },
    left: {
      style: 'thin',
      color: {
        rgb: '000000',
      },
    },
    right: {
      style: 'thin',
      color: {
        rgb: '000000',
      },
    },
  };
  
  // 列头样式：加粗、居中、宋体10号字、带边框
  const headerStyle = {
    font: { name: '宋体', sz: 10, bold: true },
    alignment: { horizontal: 'center', vertical: 'center' },
    border: borderStyle
  };
  
  // 数据单元格样式：宋体10号字、带边框、白色背景
  const dataStyle = {
    font: { name: '宋体', sz: 10 },
    alignment: { vertical: 'center' },
    fill: { fgColor: { rgb: 'FFFFFF' } },
    border: borderStyle
  };
  
  // 应用样式到所有单元格（包括空值单元格）
  for (let row = range.s.r; row <= range.e.r; row++) {
    for (let col = range.s.c; col <= range.e.c; col++) {
      const cellAddress = XLSX.utils.encode_cell({ r: row, c: col });
      
      // 如果单元格不存在，创建一个空单元格并应用样式
      if (!ws[cellAddress]) {
        ws[cellAddress] = { v: '', t: 's', s: row < headerCount ? headerStyle : dataStyle };
      } else {
        ws[cellAddress].s = row < headerCount ? headerStyle : dataStyle;
      }
    }
  }
  
  // 设置列宽
  const colWidths = [];
  for (let col = range.s.c; col <= range.e.c; col++) {
    colWidths.push({ wch: 15 });
  }
  ws['!cols'] = colWidths;
};

const exportCurrentPage = () => {
  const data = getCurrentPageData();
  if (data.length === 0) {
    ElMessage.warning('暂无数据可导出');
    return;
  }
  try {
    const fields = displayFields.value;
    const headers = fields.map((field: any) => field.fieldText || field.fieldName);
    const rows = data.map((row: any) => fields.map((field: any) => getCellValue(row, field)));
    const ws = XLSX.utils.aoa_to_sheet([headers, ...rows]);
    
    // 应用样式
    applyStyles(ws, 1);
    
    const wb = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(wb, ws, reportName.value);
    
    // 生成文件名
    const fileName = `${reportName.value}_${formatDateTime(new Date())}.xlsx`;
    
    // 使用 Blob 方式触发下载，让浏览器弹出保存对话框
    const wbout = XLSX.write(wb, { bookType: 'xlsx', type: 'array' });
    const blob = new Blob([wbout], { type: 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
    
    ElMessage.success('导出成功');
  } catch (error: any) {
    console.error('导出失败:', error);
    ElMessage.error('导出失败');
  }
};

const exportAll = async () => {
  if (allReportData.value.length === 0) {
    ElMessage.warning('暂无数据可导出');
    return;
  }
  exportLoading.value = true;
  try {
    const fields = displayFields.value;
    const headers = fields.map((field: any) => field.fieldText || field.fieldName);
    const rows = allReportData.value.map((row: any) => fields.map((field: any) => getCellValue(row, field)));
    const ws = XLSX.utils.aoa_to_sheet([headers, ...rows]);
    
    // 应用样式
    applyStyles(ws, 1);
    
    const wb = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(wb, ws, reportName.value);
    
    // 生成文件名
    const fileName = `${reportName.value}_${formatDateTime(new Date())}.xlsx`;
    
    // 使用 Blob 方式触发下载，让浏览器弹出保存对话框
    const wbout = XLSX.write(wb, { bookType: 'xlsx', type: 'array' });
    const blob = new Blob([wbout], { type: 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
    
    ElMessage.success(`导出成功，共 ${allReportData.value.length} 条数据`);
  } catch (error: any) {
    console.error('导出全部失败:', error);
    ElMessage.error('导出全部失败');
  } finally {
    exportLoading.value = false;
  }
};

const goBack = () => {
  router.push('/report/design');
};

onMounted(() => {
  loadReportDetail();
});

// 监听路由参数变化，重新加载报表数据
watch(
  () => route.params.id,
  async (newId) => {
    if (newId && Number(newId) !== reportId.value) {
      reportId.value = Number(newId);
      await loadReportDetail();
    }
  },
  { immediate: false }
);
</script>

<style scoped>
.report-preview-container {
  padding: 5px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.params-container {
  margin-bottom: 10px;
  padding: 5px 5px 5px 5px;
  border: 1px solid #e4e7ed;
  border-radius: 4px;
  background-color: #fafafa;
}

.params-container :deep(.el-form-item) {
  margin-bottom: 5px !important;
}

.params-container :deep(.el-row:last-child) {
  margin-bottom: 0;
}

.result-container {
  margin-top: 20px;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}

.total-cell {
  font-weight: bold;
  color: #f56c6c;
}

/* 表格列名加粗 */
:deep(.el-table__header .cell) {
  font-weight: bold !important;
  text-align: center !important;
}

/* 全局搜索popover样式 */
:deep(.global-search-popover) {
  z-index: 3000 !important;
  min-width: 400px !important;
  max-width: 1400px !important;
  width: max-content !important;
}

/* 全局搜索触发器样式 */
.global-search-trigger-input {
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 24px;
  line-height: 24px;
  padding: 0 10px;
  border: 1px solid #dcdfe6;
  border-radius: 4px;
  background-color: #fff;
  cursor: pointer;
  transition: border-color 0.2s;
  user-select: none;
  box-sizing: border-box;
}

.global-search-trigger-input:hover {
  border-color: #c0c4cc;
}

.global-search-trigger-input.is-disabled {
  cursor: not-allowed;
  opacity: 0.5;
}

.global-search-trigger-text {
  flex: 1;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: #a8abb2;
  font-size: 14px;
  line-height: 24px;
}

.global-search-trigger-text.has-value {
  color: #303133;
}

.global-search-trigger-icons {
  display: flex;
  align-items: center;
  color: #909399;
  font-size: 14px;
  line-height: 24px;
}

/* 全局搜索面板 */
.global-search-popover-panel {
  background: #fff;
  padding: 12px;
}

.global-search-popover-header {
  display: flex;
  align-items: center;
  margin-bottom: 10px;
}

/* 合计行样式 */
:deep(.el-table__footer-wrapper .el-table__row) {
  background-color: #fef0f0 !important;
}

:deep(.el-table__footer-wrapper tbody td) {
  background-color: #fef0f0 !important;
  font-weight: bold !important;
  color: #e6a23c !important;
}

:deep(.el-table__footer-wrapper .cell) {
  font-weight: bold !important;
  color: #e6a23c !important;
}
</style>
